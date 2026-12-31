using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Anchors;
using HyperText.Style;
using HyperText.Style.Anchors;

namespace HyperText.Layout.Boxes;

// A part of the box tree: a box, an inline element, or text. The tree differs from the document,
// because hidden elements do not have boxes, and because some boxes do not have an element.
internal abstract class LayoutNode
{
    private bool _hasNumberedDescendants;

    public LayoutTree Tree { get; }

    // The element or text in the document. Anonymous boxes lack it. Generated content has the
    // element that it belongs to.
    public Node? Source { get; }

    // The part of the element, if this is generated content such as "::before".
    public CssPseudoElement? PseudoElement { get; }

    public ComputedStyle Style { get; protected set; }

    public LayoutContainer? Parent { get; set; }

    // The number of the column that a scroll mark belongs to, or null for all other nodes
    public int? ColumnIndex { get; set; }

    // The scroll buttons and marks of the element, or null if there are none
    public ScrollParts? ScrollParts { get; set; }

    // Whether a part such as "::before" uses its element as an anchor.
    public bool IsImplicitAnchor { get; set; }

    // Whether the place of other boxes can depend on this one.
    public bool IsAnchor => IsImplicitAnchor || AnchorNames.IsAnchor(Style);

    // The place in the order of the document, after an ancestor numbered its descendants
    public int Order { get; private set; }

    public bool IsAnonymous => Source is null;

    // Whether this is a part of a line, together with its neighbors.
    public abstract bool IsInlineLevel { get; }

    public virtual bool IsFloating => false;

    public virtual bool IsAbsolute => false;

    public bool IsFloatingOrAbsolute => IsFloating || IsAbsolute;

    protected LayoutNode(LayoutTree tree, Node? source, ComputedStyle style, CssPseudoElement? pseudoElement)
    {
        Tree = tree;
        Source = source;
        Style = style;
        PseudoElement = pseudoElement;
    }

    // Whether the property "visibility" shows the node. A box around it can also be hidden because
    // its anchor is missing. This is only known after the layout.
    public bool IsVisible => Style.Text.Visibility is CssValueKeyword.Visible && !IsInHiddenBox;

    public bool IsInHiddenBox => Tree.HasAnchoredBoxes && AnchoredState.IsInHiddenBox(this);

    // Numbers all descendants. In a flexbox or grid, the property "order" also counts. The root of
    // the tree is a new object after each change of the boxes, so once is enough for it.
    public void NumberDescendants()
    {
        if (_hasNumberedDescendants)
        {
            return;
        }

        _hasNumberedDescendants = true;
        var number = 0;
        var nodes = new Stack<LayoutNode>();
        nodes.Push(this);
        while (nodes.TryPop(out var node))
        {
            node.Order = number;
            number++;
            if (node is not LayoutContainer { Children: { Count: > 0 } children })
            {
                continue;
            }

            if (node is LayoutBox { Kind: LayoutBoxKind.Flex or LayoutBoxKind.Grid } && children.Exists(static child => GetItemOrder(child) != 0))
            {
                children = [.. children.OrderBy(GetItemOrder)];
            }

            for (var i = children.Count - 1; i >= 0; i--)
            {
                nodes.Push(children[i]);
            }
        }
    }

    // Whether the node is before another one in the order of the tree. An ancestor is before its
    // descendants.
    public bool IsBefore(LayoutNode other)
    {
        return Tree.GetPlaceInOrder(this) < Tree.GetPlaceInOrder(other);
    }

    public int CountAncestors()
    {
        var count = 0;
        for (var ancestor = Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            count++;
        }

        return count;
    }

    // Whether another node is an ancestor of this one, or this one itself.
    public bool IsInside(LayoutNode ancestor)
    {
        var node = this;
        while (node is not null && node != ancestor)
        {
            node = node.Parent;
        }

        return node is not null;
    }

    // The next box around this one. Inline elements are not boxes.
    public LayoutBox? FindContainingBox()
    {
        var node = Parent;
        while (node is not null and not LayoutBox)
        {
            node = node.Parent;
        }

        return node as LayoutBox;
    }

    // An absolute box is not an item of the flexbox or grid around it.
    private static int GetItemOrder(LayoutNode child)
    {
        return child.IsAbsolute
            ? 0
            : child.Style.Flex.Order;
    }
}
