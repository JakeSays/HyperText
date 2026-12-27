using Std.Html.Dom.Elements;

namespace Std.Html.Editing.Tables;

// The rows and columns that a cell covers
internal sealed class GridCell
{
    public TableCellElement Element { get; }

    public int Row { get; }

    public int Column { get; }

    public int RowCount { get; }

    public int ColumnCount { get; }

    // The first row below the cell
    public int RowEnd => Row + RowCount;

    // The first column after the cell
    public int ColumnEnd => Column + ColumnCount;

    public GridCell(TableCellElement element, int row, int column, int rowCount, int columnCount)
    {
        Element = element;
        Row = row;
        Column = column;
        RowCount = rowCount;
        ColumnCount = columnCount;
    }
}
