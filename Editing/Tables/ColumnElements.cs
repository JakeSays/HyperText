using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;

namespace HyperText.Editing.Tables;

// Changes the "col" elements of a table together with its columns. Most tables in messages do not
// have any.
internal static class ColumnElements
{
    // Adds a column that looks like the given one.
    public static void Insert(TableElement table, int model, bool isAfter)
    {
        if (Find(table, model) is not { } column)
        {
            return;
        }

        if (column.Count > 1)
        {
            column.Element.Span = column.Count + 1;
            return;
        }

        var reference = isAfter
            ? column.Element.NextSibling
            : column.Element;
        column.Element.Parent!.InsertBefore(StructureEditor.CloneEmpty(column.Element), reference);
    }

    // Deletes the columns from the first one up to the end, which stays.
    public static void Delete(TableElement table, int start, int end)
    {
        foreach (var column in GridColumn.FindAll(table))
        {
            var count = int.Min(column.End, end) - int.Max(column.Start, start);
            if (count <= 0)
            {
                continue;
            }

            if (count < column.Count)
            {
                column.Element.Span = column.Count - count;
                continue;
            }

            var group = column.Element.Parent as TableColumnElement;
            column.Element.Remove();
            if (group is not null && group.FirstElementChild is null)
            {
                group.Remove();
            }
        }
    }

    // Makes one column of a column and the next one.
    public static void Merge(TableElement table, int column)
    {
        var first = Isolate(table, column);
        var second = Isolate(table, column + 1);
        if (first is not null && second is not null)
        {
            var width = TableLength.Find(second);
            TableLength.Change(first, firstWidth => width is { } other && other.Unit == firstWidth.Unit
                ? firstWidth.Number + other.Number
                : firstWidth.Number);
        }

        Delete(table, column + 1, column + 2);
    }

    // Makes several columns with the same width of one.
    public static void Split(TableElement table, int column, int count)
    {
        if (Isolate(table, column) is not { } element)
        {
            return;
        }

        TableLength.Change(element, width => width.Number / count);
        for (var i = 1; i < count; i++)
        {
            element.Parent!.InsertBefore(StructureEditor.CloneEmpty(element), element.NextSibling);
        }
    }

    // Adds an element for each column to a table that does not have any.
    public static void Create(TableElement table, int count)
    {
        var group = table.Document.CreateElement(HtmlTag.Colgroup);
        for (var i = 0; i < count; i++)
        {
            group.AppendChild(table.Document.CreateElement(HtmlTag.Col));
        }

        var reference = table.FirstElementChild;
        while (reference is TableCaptionElement)
        {
            reference = reference.NextElementSibling;
        }

        table.InsertBefore(group, reference);
    }

    // The element that only describes this column. An element for several columns becomes up to
    // three of them. The result is null if the table does not have an element for the column.
    public static TableColumnElement? Isolate(TableElement table, int column)
    {
        if (Find(table, column) is not { } found)
        {
            return null;
        }

        var element = found.Element;
        var parent = element.Parent!;
        if (column > found.Start)
        {
            parent.InsertBefore(CreatePart(element, column - found.Start), element);
        }

        if (column + 1 < found.End)
        {
            parent.InsertBefore(CreatePart(element, found.End - column - 1), element.NextSibling);
        }

        SetCount(element, 1);
        return element;
    }

    private static GridColumn? Find(TableElement table, int column)
    {
        return GridColumn.FindAll(table).Find(candidate => candidate.Start <= column && candidate.End > column);
    }

    private static TableColumnElement CreatePart(TableColumnElement element, int count)
    {
        var part = (TableColumnElement)StructureEditor.CloneEmpty(element);
        SetCount(part, count);
        return part;
    }

    private static void SetCount(TableColumnElement element, int count)
    {
        if (count == 1)
        {
            element.RemoveAttribute(HtmlAttribute.Span);
        }
        else
        {
            element.Span = count;
        }
    }
}
