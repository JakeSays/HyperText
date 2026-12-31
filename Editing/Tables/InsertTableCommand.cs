using System.Globalization;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;

namespace HyperText.Editing.Tables;

// Replaces the selection by a table with empty cells. The caret is in the first one at the end.
internal sealed class InsertTableCommand : ContentCommand
{
    // The usual look in mail programs. Every cell has its own styles, because not all programs
    // understand style sheets.
    private const string TableStyle = "border-collapse: collapse; width: 100%";
    private const string CellStyle = "border: 1px solid #a0a0a0; padding: 4px; vertical-align: top; width: ";

    private readonly int _rowCount;
    private readonly int _columnCount;

    public InsertTableCommand(int rowCount, int columnCount)
    {
        _rowCount = rowCount;
        _columnCount = columnCount;
    }

    // A paragraph, the table, its body, a row, a cell, and the line break in it
    internal override int CountAddedLevels(EditSession session)
    {
        return 6;
    }

    protected override void Change(EditSession session)
    {
        new ContentRemover(session).RemoveSelection();
        var table = CreateTable(session.Document);
        var content = session.Document.CreateFragment();
        content.AppendChild(table);
        new ContentInserter(session).Insert(content);
        foreach (var cell in new TableGrid(table).Cells)
        {
            session.ApplyDefaultFormat(cell.Element);
        }

        session.SetCaret(session.Paragraphs.FindFirstIn(table)!.FindPosition(0));
    }

    private TableElement CreateTable(Document document)
    {
        const string NoSpace = "0";
        const string SmallSpace = "4";
        const int Digits = 2;
        const double WholeWidth = 100;
        var width = double.Round(WholeWidth / _columnCount, Digits).ToString(CultureInfo.InvariantCulture);
        var table = (TableElement)document.CreateElement(HtmlTag.Table);
        table.SetAttribute(HtmlAttribute.Cellspacing, NoSpace);
        table.SetAttribute(HtmlAttribute.Cellpadding, SmallSpace);
        table.SetAttribute(HtmlAttribute.Style, TableStyle);
        var body = table.AppendChild(document.CreateElement(HtmlTag.Tbody));
        for (var row = 0; row < _rowCount; row++)
        {
            var rowElement = body.AppendChild(document.CreateElement(HtmlTag.Tr));
            for (var column = 0; column < _columnCount; column++)
            {
                var cell = rowElement.AppendChild(document.CreateElement(HtmlTag.Td));
                cell.SetAttribute(HtmlAttribute.Style, $"{CellStyle}{width}%");
                cell.AppendChild(document.CreateElement(HtmlTag.Br));
            }
        }

        return table;
    }
}
