namespace HyperText.Layout.Tables;

// A cell over several columns.
internal readonly struct TableSpanningCell
{
    public TableCellSize Size { get; }

    public int StartColumn { get; }

    public int Span { get; }

    public TableSpanningCell(TableCellSize size, int startColumn, int span)
    {
        Size = size;
        StartColumn = startColumn;
        Span = span;
    }
}
