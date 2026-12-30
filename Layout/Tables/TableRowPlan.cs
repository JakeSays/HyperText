using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// The size of a row, after the table distributed its height.
internal readonly struct TableRowPlan
{
    public LayoutUnit BlockSize { get; }

    // The first cell in the list of the table, and the number of cells
    public int StartCell { get; }

    public int CellCount { get; }

    public LayoutUnit? Baseline { get; }

    // Whether "visibility: collapse" hides the row.
    public bool IsCollapsed { get; }

    public TableRowPlan(LayoutUnit blockSize, int startCell, int cellCount, LayoutUnit? baseline, bool isCollapsed)
    {
        BlockSize = blockSize;
        StartCell = startCell;
        CellCount = cellCount;
        Baseline = baseline;
        IsCollapsed = isCollapsed;
    }

    public bool HasSameSize(TableRowPlan other)
    {
        return BlockSize == other.BlockSize
            && CellCount == other.CellCount
            && Baseline == other.Baseline
            && IsCollapsed == other.IsCollapsed;
    }
}
