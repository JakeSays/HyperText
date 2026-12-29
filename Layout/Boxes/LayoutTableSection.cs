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

internal sealed class LayoutTableSection : LayoutBox
{
    protected override bool CanBreak => true;

    public LayoutTableSection(LayoutTree tree, Node? source, ComputedStyle style, CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, LayoutBoxKind.TableSection, pseudoElement)
    {
    }

    public override void Add(LayoutNode child)
    {
        if (child is LayoutTableRow)
        {
            Append(child);
            return;
        }

        if (LastChild is not LayoutTableRow { IsAnonymous: true } row)
        {
            var display = new StyleDisplay(CssValueKeyword.TableRow, CssValueKeyword.TableRow);
            row = new LayoutTableRow(Tree, null, Tree.CreateAnonymousStyle(Style, display));
            Append(row);
        }

        row.Add(child);
    }

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        return TableSectionLayoutAlgorithm.Layout(this, space, geometry, input);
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
