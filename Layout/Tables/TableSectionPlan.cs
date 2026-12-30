namespace HyperText.Layout.Tables;

// The rows that belong to a section of a table.
internal readonly struct TableSectionPlan
{
    public int StartRow { get; }

    public int RowCount { get; }

    public TableSectionPlan(int startRow, int rowCount)
    {
        StartRow = startRow;
        RowCount = rowCount;
    }
}
