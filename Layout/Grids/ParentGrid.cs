namespace HyperText.Layout.Grids;

// The place of a subgrid in the grid around it
internal sealed class ParentGrid
{
    private readonly GridArea _area;
    private readonly bool _hasReversedColumns;
    private readonly bool _hasReversedRows;

    public GridLineResolver Lines { get; }

    // Whether the rows of the subgrid run in the direction of those of the grid around it.
    public bool IsParallel { get; }

    // The area contains the tracks that the subgrid uses, in its own direction. The span is
    // automatic for tracks of its own.
    public ParentGrid(GridLineResolver lines, GridArea area, bool isParallel, bool hasReversedColumns, bool hasReversedRows)
    {
        Lines = lines;
        _area = area;
        IsParallel = isParallel;
        _hasReversedColumns = hasReversedColumns;
        _hasReversedRows = hasReversedRows;
    }

    // The tracks of the grid around the subgrid, or null if the subgrid has its own tracks in this
    // direction
    public GridSpan? FindSpan(GridAxis axis)
    {
        var span = _area.GetSpan(axis);
        return span.IsFinal
            ? span
            : null;
    }

    // Whether the numbers of the lines count from the other end.
    public bool IsReversed(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _hasReversedColumns
            : _hasReversedRows;
    }

    public GridAxis GetParentAxis(GridAxis axis)
    {
        return IsParallel
            ? axis
            : axis.Opposite;
    }
}
