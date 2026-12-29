using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragmentation;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Tables;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Boxes;

internal sealed class LayoutTable : LayoutBox
{
    private TableGrid? _grid;
    private TableBorders? _borders;
    private List<TableColumn>? _columns;

    // The captions, columns and sections in the order of the layout
    public TableGrid Grid => _grid ??= new TableGrid(this);

    public TableBorders Borders => _borders ??= TableBorders.Create(this);

    // How wide each column can be. This does not depend on the space for the table.
    public List<TableColumn> Columns => _columns ??= TableColumnFinder.Find(this);

    public bool HasCollapsedBorders => Style.List.BorderCollapse is CssValueKeyword.Collapse;

    // Whether only the first row counts for the width of the columns.
    public bool IsFixedLayout => Style.Box.TableLayout is CssValueKeyword.Fixed
        && !Style.LogicalWidth.HasAuto
        && SizeKeywords.Find(Style.LogicalWidth) is not SizeKeyword.MaxContent;

    // The distance between the cells
    public LogicalSize BorderSpacing => HasCollapsedBorders
        ? default
        : new LogicalSize(
            LayoutUnit.FromPixels(Style.List.WebkitBorderHorizontalSpacing),
            LayoutUnit.FromPixels(Style.List.WebkitBorderVerticalSpacing));

    protected override bool CanBreak => true;

    public LayoutTable(LayoutTree tree, Node? source, ComputedStyle style, CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, LayoutBoxKind.Table, pseudoElement)
    {
    }

    public override void Add(LayoutNode child)
    {
        if (child is LayoutBox
            {
                Kind: LayoutBoxKind.TableCaption
                    or LayoutBoxKind.TableColumnGroup
                    or LayoutBoxKind.TableColumn
                    or LayoutBoxKind.TableSection,
            })
        {
            Append(child);
            return;
        }

        if (LastChild is not LayoutTableSection { IsAnonymous: true } section)
        {
            var display = new StyleDisplay(CssValueKeyword.TableRowGroup, CssValueKeyword.TableRowGroup);
            section = new LayoutTableSection(Tree, null, Tree.CreateAnonymousStyle(Style, display));
            Append(section);
        }

        section.Add(child);
    }

    public LayoutUnit ComputeInlineSize(ConstraintSpace space, BoxStrut borderPadding)
    {
        return TableLayoutAlgorithm.ComputeInlineSize(this, space, borderPadding);
    }

    public LayoutUnit ComputeCaptionBlockSize(ConstraintSpace space)
    {
        var geometry = BoxSizes.ComputeInitialGeometry(space, this);
        return new TableLayoutAlgorithm(this, space, geometry).ComputeCaptionBlockSize();
    }

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        return TableLayoutAlgorithm.Layout(this, space, geometry, input);
    }

    protected override MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize)
    {
        return new TableLayoutAlgorithm(this, space, geometry).ComputeMinMaxSizes();
    }
}
