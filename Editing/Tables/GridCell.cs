using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Editing.Tables;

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

    // Changes how many rows the element covers. This object keeps the old number, because a change
    // of the table needs another grid.
    public void SetRowCount(int count)
    {
        // Zero means the rest of the section, however many rows it has.
        if (Element.RowSpan != 0)
        {
            SetRowCount(Element, count);
        }
    }

    public void SetColumnCount(int count)
    {
        SetColumnCount(Element, count);
    }

    public static void SetRowCount(TableCellElement element, int count)
    {
        if (count == 1)
        {
            element.RemoveAttribute(HtmlAttribute.Rowspan);
        }
        else
        {
            element.RowSpan = count;
        }
    }

    public static void SetColumnCount(TableCellElement element, int count)
    {
        if (count == 1)
        {
            element.RemoveAttribute(HtmlAttribute.Colspan);
        }
        else
        {
            element.ColumnSpan = count;
        }
    }
}
