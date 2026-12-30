using System.Collections.Generic;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Tables;

// The table that the user works in, and the selected cells of it
internal sealed class TableSelection
{
    public TableElement Table { get; }

    // The cell with the caret, or all cells with selected paragraphs. There is always at least one.
    public List<TableCellElement> Cells { get; }

    private TableSelection(TableElement table, List<TableCellElement> cells)
    {
        Table = table;
        Cells = cells;
    }

    // Finds the innermost table that contains the whole selection, or null.
    public static TableSelection? Find(EditSession session)
    {
        if (session.FindCells() is { } range)
        {
            return new TableSelection(range.Grid.Table, range.Cells.ConvertAll(static cell => cell.Element));
        }

        var paragraphs = new BlockEditor(session).FindSelected();
        if (paragraphs.Count == 0)
        {
            return null;
        }

        for (var element = paragraphs[0].Block; element is not null && element != session.Root; element = element.ParentElement)
        {
            if (element is TableElement table && table.Contains(paragraphs[^1].Block) && FindCells(table, paragraphs) is { Count: > 0 } cells)
            {
                return new TableSelection(table, cells);
            }
        }

        return null;
    }

    private static List<TableCellElement> FindCells(TableElement table, List<Paragraph> paragraphs)
    {
        var cells = new List<TableCellElement>();
        foreach (var paragraph in paragraphs)
        {
            if (CellRange.FindCell(table, paragraph.Block) is { } cell && (cells.Count == 0 || cells[^1] != cell))
            {
                cells.Add(cell);
            }
        }

        return cells;
    }
}
