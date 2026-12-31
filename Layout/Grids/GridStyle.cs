using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Grids;

// The properties of a grid container in a form that the layout can use.
internal sealed class GridStyle
{
    private readonly TrackList _columns;
    private readonly TrackList _rows;
    private readonly TrackRepeater _automaticColumns;
    private readonly TrackRepeater _automaticRows;
    private readonly BoxAlignment _columnAlignment;
    private readonly BoxAlignment _rowAlignment;

    public ComputedStyle Style { get; }

    public GridTemplateAreas? Areas { get; }

    // The direction in which the grid looks for a free place: along a row, or along a column.
    public GridAxis MajorAxis { get; }

    // Whether later content fills gaps between the content before it.
    public bool IsDense { get; }

    public GridStyle(ComputedStyle style)
    {
        Style = style;
        var flex = style.Flex;
        _columns = TrackList.Create(flex.GridTemplateColumns);
        _rows = TrackList.Create(flex.GridTemplateRows);
        _automaticColumns = TrackList.CreateAutomatic(flex.GridAutoColumns);
        _automaticRows = TrackList.CreateAutomatic(flex.GridAutoRows);
        _columnAlignment = BoxAlignment.Create(flex.JustifyContent);
        _rowAlignment = BoxAlignment.Create(flex.AlignContent);
        Areas = GridTemplateAreas.Create(flex.GridTemplateAreas);
        MajorAxis = HasFlowKeyword(flex.GridAutoFlow, CssValueKeyword.Column)
            ? GridAxis.Columns
            : GridAxis.Rows;
        IsDense = HasFlowKeyword(flex.GridAutoFlow, CssValueKeyword.Dense);
    }

    public TrackList GetTracks(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columns
            : _rows;
    }

    // The tracks that the grid creates for content outside of the others
    public TrackRepeater GetAutomaticTracks(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _automaticColumns
            : _automaticRows;
    }

    // The alignment of all tracks in a container that is larger
    public BoxAlignment GetContentAlignment(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columnAlignment
            : _rowAlignment;
    }

    // The space between two tracks. The word "normal" leads to the gap of the grid around a
    // subgrid, or to none.
    public StyleLength GetGap(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? Style.Flex.ColumnGap
            : Style.Flex.RowGap;
    }

    private static bool HasFlowKeyword(CssValue flow, CssValueKeyword keyword)
    {
        if (flow is not CssListValue list)
        {
            return flow is CssKeywordValue single && single.Keyword == keyword;
        }

        foreach (var value in list.Values)
        {
            if (value is CssKeywordValue word && word.Keyword == keyword)
            {
                return true;
            }
        }

        return false;
    }
}
