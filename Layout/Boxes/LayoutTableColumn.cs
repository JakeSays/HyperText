using System;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragmentation;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Style;

namespace Std.Html.Layout.Boxes;

// The element "col" or "colgroup". It only defines widths, borders and backgrounds of cells.
internal sealed class LayoutTableColumn : LayoutBox
{
    // The number of columns. For a group with columns inside, only those count.
    public int Span { get; }

    public bool IsGroup => Kind is LayoutBoxKind.TableColumnGroup;

    public LayoutTableColumn(LayoutTree tree, Node? source, ComputedStyle style, LayoutBoxKind kind, int span, CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, kind, pseudoElement)
    {
        Span = span;
    }

    // A column does not have any content, and a group only contains columns.
    public override void Add(LayoutNode child)
    {
        if (IsGroup && child is LayoutTableColumn { IsGroup: false })
        {
            Append(child);
        }
    }

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        throw new InvalidOperationException("A column does not have a layout.");
    }

    protected override MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize)
    {
        throw new InvalidOperationException("A column does not have a layout.");
    }
}
