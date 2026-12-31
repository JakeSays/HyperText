using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

// A part of the box tree with content.
internal abstract class LayoutContainer : LayoutNode
{
    private readonly List<LayoutNode> _children = [];

    public List<LayoutNode> Children => _children;

    public LayoutNode? LastChild => _children.Count == 0
        ? null
        : _children[^1];

    // The name for style sheets if this is a part of a form field, or null
    public string? PartName { get; set; }

    // Whether boxes with "position: fixed" inside relate to this part, and not to the window.
    public abstract bool ContainsFixedBoxes { get; }

    public abstract bool ContainsAbsoluteBoxes { get; }

    protected LayoutContainer(LayoutTree tree, Node? source, ComputedStyle style, CssPseudoElement? pseudoElement)
        : base(tree, source, style, pseudoElement)
    {
    }

    // Adds a child at the end, together with the anonymous boxes that the standard demands around
    // it.
    public virtual void Add(LayoutNode child)
    {
        if (!NeedsTable(child))
        {
            Append(child);
            return;
        }

        // Neighboring parts of a table share the same anonymous table.
        if (LastChild is not LayoutTable { IsAnonymous: true } table)
        {
            var display = this is LayoutInline
                ? new StyleDisplay(CssValueKeyword.Inline, CssValueKeyword.Table)
                : new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.Table);
            table = new LayoutTable(Tree, null, Tree.CreateAnonymousStyle(Style, display));
            Append(table);
        }

        table.Add(child);
    }

    protected void Append(LayoutNode child)
    {
        child.Parent = this;
        _children.Add(child);
    }

    // Puts a new container around some of the children.
    protected void Wrap(LayoutContainer wrapper, int start, int count)
    {
        for (var i = start; i < start + count; i++)
        {
            wrapper.Append(_children[i]);
        }

        _children.RemoveRange(start, count);
        wrapper.Parent = this;
        _children.Insert(start, wrapper);
    }

    // Whether the child is a part of a table whose parent is missing.
    protected bool NeedsTable(LayoutNode child)
    {
        if (child is not LayoutBox box)
        {
            return false;
        }

        var kind = (this as LayoutBox)?.Kind;
        switch (box.Kind)
        {
            case LayoutBoxKind.TableColumn:
                return kind is not LayoutBoxKind.Table and not LayoutBoxKind.TableColumnGroup;
            case LayoutBoxKind.TableColumnGroup:
            case LayoutBoxKind.TableCaption:
            case LayoutBoxKind.TableSection:
                return kind is not LayoutBoxKind.Table;
            case LayoutBoxKind.TableRow:
                return kind is not LayoutBoxKind.TableSection;
            case LayoutBoxKind.TableCell:
                return kind is not LayoutBoxKind.TableRow;
            case LayoutBoxKind.Block:
            case LayoutBoxKind.Flex:
            case LayoutBoxKind.Grid:
            case LayoutBoxKind.Table:
            case LayoutBoxKind.ListMarker:
            case LayoutBoxKind.Replaced:
                return false;
            default:
                throw new InvalidOperationException($"The kind {box.Kind} is not defined.");
        }
    }
}
