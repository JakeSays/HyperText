using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Editing.Tables;

// The places of all cells of a table according to the HTML Standard. A cell can cover several rows
// and columns.
internal sealed class TableGrid
{
    // The cell at each place. Some rows can be shorter than others.
    private readonly List<List<GridCell?>> _places = [];

    public TableElement Table { get; }

    // The rows as the user sees them: the head comes first and the foot last.
    public List<TableRowElement> Rows { get; } = [];

    // All cells, row by row
    public List<GridCell> Cells { get; } = [];

    public int ColumnCount { get; private set; }

    public TableGrid(TableElement table)
    {
        Table = table;
        foreach (var element in table.Rows)
        {
            if (element is TableRowElement row)
            {
                Rows.Add(row);
                _places.Add([]);
            }
        }

        var start = 0;
        while (start < Rows.Count)
        {
            // A cell never continues in another section.
            var end = start + 1;
            while (end < Rows.Count && Rows[end].Parent == Rows[start].Parent)
            {
                end++;
            }

            for (var row = start; row < end; row++)
            {
                AddRow(row, end);
            }

            start = end;
        }
    }

    // The cell at a place, or null if there is none
    public GridCell? FindCell(int row, int column)
    {
        return row >= 0 && row < _places.Count && column >= 0 && column < _places[row].Count
            ? _places[row][column]
            : null;
    }

    public GridCell? FindCell(Element element)
    {
        return Cells.Find(cell => cell.Element == element);
    }

    private void AddRow(int row, int sectionEnd)
    {
        var column = 0;
        foreach (var node in Rows[row].Children)
        {
            if (node is not TableCellElement element)
            {
                continue;
            }

            while (FindCell(row, column) is not null)
            {
                column++;
            }

            // Zero means the rest of the section.
            var remainingCount = sectionEnd - row;
            var rowCount = element.RowSpan == 0
                ? remainingCount
                : int.Min(element.RowSpan, remainingCount);
            var cell = new GridCell(element, row, column, rowCount, element.ColumnSpan);
            Cells.Add(cell);
            Place(cell);
            column = cell.ColumnEnd;
        }
    }

    // If two cells overlap, the first one keeps the place.
    private void Place(GridCell cell)
    {
        for (var row = cell.Row; row < cell.RowEnd; row++)
        {
            var places = _places[row];
            while (places.Count < cell.ColumnEnd)
            {
                places.Add(null);
            }

            for (var column = cell.Column; column < cell.ColumnEnd; column++)
            {
                places[column] ??= cell;
            }
        }

        ColumnCount = int.Max(ColumnCount, cell.ColumnEnd);
    }
}
