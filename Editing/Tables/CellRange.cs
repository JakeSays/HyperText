using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Editing.Tables;

// The selected cells if the two ends of the selection are in different cells of a table. As in word
// processors, this is the rectangle between the two cells, and each cell in it is selected
// completely.
internal sealed class CellRange
{
    public TableGrid Grid { get; }

    // The selected cells, row by row
    public List<GridCell> Cells { get; }

    public int FirstRow { get; private set; }

    // The first row below the rectangle
    public int RowEnd { get; private set; }

    public int FirstColumn { get; private set; }

    // The first column after the rectangle
    public int ColumnEnd { get; private set; }

    // The cells with the two ends of the selection
    public TableCellElement Start { get; }

    public TableCellElement End { get; }

    private CellRange(TableGrid grid, GridCell first, GridCell second)
    {
        Grid = grid;
        Start = first.Element;
        End = second.Element;
        FirstRow = first.Row;
        RowEnd = first.RowEnd;
        FirstColumn = first.Column;
        ColumnEnd = first.ColumnEnd;
        Include(second);

        // A cell that covers several rows or columns can make the rectangle larger, and then it can
        // touch further cells.
        while (Grid.Cells.Find(cell => Touches(cell) && !Includes(cell)) is { } cell)
        {
            Include(cell);
        }

        Cells = Grid.Cells.FindAll(Includes);
    }

    // Finds the innermost table with both positions. The result is null if they are in the same
    // cell, or if one of them is outside of all cells.
    public static CellRange? Find(Element root, DomPosition start, DomPosition end)
    {
        var node = start.Node;
        while (node is not null && node != root && !(node is TableElement && node.Contains(end.Node)))
        {
            node = node.Parent;
        }

        if (node is not TableElement table || node == root)
        {
            return null;
        }

        var firstElement = FindCell(table, start.Node) ?? FindCellBeside(table, start, true);
        var secondElement = FindCell(table, end.Node) ?? FindCellBeside(table, end, false);
        if (firstElement is null || secondElement is null || firstElement == secondElement)
        {
            return null;
        }

        var grid = new TableGrid(table);
        return grid.FindCell(firstElement) is { } first && grid.FindCell(secondElement) is { } second
            ? new CellRange(grid, first, second)
            : null;
    }

    // The cell of a table that contains a node, which can also be in an inner table
    public static TableCellElement? FindCell(TableElement table, Node node)
    {
        for (var current = node; current is not null && current != table; current = current.Parent)
        {
            if (current is TableCellElement cell && FindTable(cell) == table)
            {
                return cell;
            }
        }

        return null;
    }

    // Whether a node is a selected cell or in one of them
    public bool Contains(Node node)
    {
        return FindCell(Grid.Table, node) is { } element && Cells.Exists(cell => cell.Element == element);
    }

    // The first cell after a position between the parts of a table, or the last one before it. The
    // result is null for other positions, for example in the caption.
    private static TableCellElement? FindCellBeside(TableElement table, DomPosition position, bool isAfter)
    {
        if (position.Node is not (TableElement or TableSectionElement or TableRowElement))
        {
            return null;
        }

        TableCellElement? result = null;
        foreach (var node in table.Descendants)
        {
            if (node is not TableCellElement cell || FindTable(cell) != table)
            {
                continue;
            }

            if (isAfter && DomPosition.GetBefore(cell).CompareTo(position) >= 0)
            {
                return cell;
            }

            if (!isAfter && DomPosition.GetAfter(cell).CompareTo(position) <= 0)
            {
                result = cell;
            }
        }

        return result;
    }

    private static TableElement? FindTable(TableCellElement cell)
    {
        return cell.Parent is TableRowElement row
            ? row.Parent as TableElement ?? row.Parent?.Parent as TableElement
            : null;
    }

    private bool Touches(GridCell cell)
    {
        return cell.Row < RowEnd && cell.RowEnd > FirstRow && cell.Column < ColumnEnd && cell.ColumnEnd > FirstColumn;
    }

    private bool Includes(GridCell cell)
    {
        return cell.Row >= FirstRow && cell.RowEnd <= RowEnd && cell.Column >= FirstColumn && cell.ColumnEnd <= ColumnEnd;
    }

    private void Include(GridCell cell)
    {
        FirstRow = int.Min(FirstRow, cell.Row);
        RowEnd = int.Max(RowEnd, cell.RowEnd);
        FirstColumn = int.Min(FirstColumn, cell.Column);
        ColumnEnd = int.Max(ColumnEnd, cell.ColumnEnd);
    }
}
