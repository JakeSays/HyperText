using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Style;

namespace Std.Html.Layout.Boxes;

// A part of the box tree: a box, an inline element, or text. The tree differs from the document, because hidden elements do not
// have boxes, and because some boxes do not have an element.
internal abstract class LayoutNode
{
    public LayoutTree Tree { get; }

    // The element or text in the document. Anonymous boxes lack it. Generated content has the element that it belongs to.
    public Node? Source { get; }

    // The part of the element, if this is generated content such as "::before".
    public CssPseudoElement? PseudoElement { get; }

    public ComputedStyle Style { get; }

    public LayoutContainer? Parent { get; set; }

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
}
