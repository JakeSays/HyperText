using System.Collections.Generic;
using System.Linq;
using HyperText.Editing.Commands;

namespace HyperText.Editing.Tables;

// Makes one cell of the selected ones. It has the look of the first cell and the content of all of
// them.
internal sealed class MergeCellsCommand : ContentCommand
{
    // The content of a cell can need a block of its own.
    internal override int CountAddedLevels(EditSession session)
    {
        return 1;
    }

    // A cell cannot continue in another part of the table, for example from the head into the body.
    protected override bool CanChange(EditSession session)
    {
        return session.FindCells() is { } range && range.Grid.Rows[range.FirstRow].Parent == range.Grid.Rows[range.RowEnd - 1].Parent;
    }

    protected override void Change(EditSession session)
    {
        if (session.FindCells() is not { } range)
        {
            return;
        }

        var target = range.Cells[0];
        CellWidths.Merge(session.Tree, range.Cells.FindAll(cell => cell.Row == range.FirstRow).ConvertAll(static cell => cell.Element));
        var mover = new CellContentMover(session, target.Element);
        foreach (var cell in range.Cells.Skip(1))
        {
            mover.Add(cell.Element);
            cell.Element.Remove();
        }

        mover.Complete();
        GridCell.SetColumnCount(target.Element, range.ColumnEnd - range.FirstColumn);
        GridCell.SetRowCount(target.Element, range.RowEnd - range.FirstRow);
        RemoveUnusedRows(range);
        RemoveUnusedColumns(range);
        if (session.Paragraphs.FindAllIn(target.Element) is [.., var last])
        {
            session.SetCaret(last.FindPosition(last.Length));
        }
    }

    // After all cells of two rows were merged, one of them does not have a cell anymore.
    private static void RemoveUnusedRows(CellRange range)
    {
        var grid = new TableGrid(range.Grid.Table);
        var unusedRows = new List<int>();
        for (var row = range.FirstRow + 1; row < range.RowEnd; row++)
        {
            if (!grid.Cells.Exists(cell => cell.Row == row))
            {
                unusedRows.Add(row);
            }
        }

        foreach (var cell in grid.Cells)
        {
            var count = unusedRows.Count(row => row > cell.Row && row < cell.RowEnd);
            if (count > 0)
            {
                cell.SetRowCount(cell.RowCount - count);
            }
        }

        unusedRows.ForEach(row => grid.Rows[row].Remove());
    }

    private static void RemoveUnusedColumns(CellRange range)
    {
        var grid = new TableGrid(range.Grid.Table);
        for (var column = range.ColumnEnd - 1; column > range.FirstColumn; column--)
        {
            if (grid.Cells.Exists(cell => cell.Column == column))
            {
                continue;
            }

            foreach (var cell in grid.Cells)
            {
                if (cell.Column < column && cell.ColumnEnd > column)
                {
                    cell.SetColumnCount(cell.Element.ColumnSpan - 1);
                }
            }

            ColumnElements.Merge(grid.Table, column - 1);
        }
    }
}
