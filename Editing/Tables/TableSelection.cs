using System.Collections.Generic;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Content;
using Std.Html.Editing.Paragraphs;

namespace Std.Html.Editing.Tables;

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
            if (FindCell(table, paragraph.Block) is { } cell && (cells.Count == 0 || cells[^1] != cell))
            {
                cells.Add(cell);
            }
        }

        return cells;
    }

    // The cell of a table that contains an element, which can also be in an inner table
    private static TableCellElement? FindCell(TableElement table, Element element)
    {
        for (var current = element; current is not null && current != table; current = current.ParentElement)
        {
            if (current is TableCellElement { Parent: TableRowElement row } cell && (row.Parent == table || row.Parent?.Parent == table))
            {
                return cell;
            }
        }

        return null;
    }
}
