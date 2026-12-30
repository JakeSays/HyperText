using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// The result of the first layout of a cell, which only serves to find the height of its row.
internal readonly struct TableCellMeasurement
{
    public LayoutUnit MinimumBlockSize { get; }

    public BoxStrut Borders { get; }

    public int Column { get; }

    // The number of rows, which never goes beyond the end of the section.
    public int RowSpan { get; }

    // Whether the style defines a height in pixels.
    public bool IsConstrained { get; }

    public bool HasPercentageDescendant { get; }

    public TableCellMeasurement(
        LayoutUnit minimumBlockSize,
        BoxStrut borders,
        int column,
        int rowSpan,
        bool isConstrained,
        bool hasPercentageDescendant)
    {
        MinimumBlockSize = minimumBlockSize;
        Borders = borders;
        Column = column;
        RowSpan = rowSpan;
        IsConstrained = isConstrained;
        HasPercentageDescendant = hasPercentageDescendant;
    }
}
