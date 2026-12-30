using System;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Tables;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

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
