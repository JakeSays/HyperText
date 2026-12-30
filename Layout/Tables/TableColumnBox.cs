using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// The place of an element for columns, whose background is behind the cells.
internal readonly struct TableColumnBox
{
    public LayoutTableColumn Column { get; }

    public int StartColumn { get; }

    public int Span { get; }

    // The offset from the first column of the table
    public LayoutUnit Offset { get; }

    public LayoutUnit Size { get; }

    public TableColumnBox(LayoutTableColumn column, int startColumn, int span, LayoutUnit offset, LayoutUnit size)
    {
        Column = column;
        StartColumn = startColumn;
        Span = span;
        Offset = offset;
        Size = size;
    }
}
