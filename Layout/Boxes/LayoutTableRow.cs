using System;
using Std.Html.Css;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragmentation;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Tables;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Boxes;

internal sealed class LayoutTableRow : LayoutBox
{
    protected override bool CanBreak => true;

    public LayoutTableRow(LayoutTree tree, Node? source, ComputedStyle style, CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, LayoutBoxKind.TableRow, pseudoElement)
    {
    }

    public override void Add(LayoutNode child)
    {
        if (child is LayoutTableCell)
        {
            Append(child);
            return;
        }

        if (LastChild is not LayoutTableCell { IsAnonymous: true } cell)
        {
            var display = new StyleDisplay(CssValueKeyword.TableCell, CssValueKeyword.FlowRoot);
            cell = new LayoutTableCell(Tree, null, Tree.CreateAnonymousStyle(Style, display));
            Append(cell);
        }

        cell.Add(child);
    }

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        return BoxBreaks.IsInvolved(space, input.Token)
            ? TableRowPartLayout.Layout(this, space, geometry, input)
            : TableRowLayoutAlgorithm.Layout(this, space, geometry);
    }

    protected override MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize)
    {
        throw new InvalidOperationException("The table measures the cells.");
    }
}
