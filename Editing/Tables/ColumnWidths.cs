using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Std.Html.Dom;
using Std.Html.Editing.Formats;

namespace Std.Html.Editing.Tables;

// The widths of columns in percent. Their sum has to stay the same if the number of columns changes. All other widths can stay as
// they are, because browsers and mail programs adjust them to the width of the table.
internal static class ColumnWidths
{
    private const string PropertyName = "width";
    private const char Unit = '%';

    // The width of each column, or null if the table does not define all of them in percent
    public static List<double>? Find(TableGrid grid)
    {
        var widths = new double?[grid.ColumnCount];
        foreach (var column in GridColumn.FindAll(grid.Table))
        {
            for (var i = column.Start; i < int.Min(column.End, widths.Length); i++)
            {
                widths[i] = Read(column.Element);
            }
        }

        foreach (var cell in grid.Cells)
        {
            if (cell.ColumnCount == 1 && Read(cell.Element) is { } width)
            {
                widths[cell.Column] = double.Max(widths[cell.Column] ?? 0, width);
            }
        }

        return widths.All(static width => width is > 0)
            ? [.. widths.Select(static width => width!.Value)]
            : null;
    }

    // Distributes the total width of the table in the relation of the new widths.
    public static void Set(TableGrid grid, List<double> widths, double total)
    {
        var factor = total / widths.Sum();
        foreach (var column in GridColumn.FindAll(grid.Table))
        {
            if (column.Start < widths.Count)
            {
                Write(column.Element, widths[column.Start] * factor);
            }
        }

        foreach (var cell in grid.Cells)
        {
            if (cell.ColumnEnd <= widths.Count)
            {
                Write(cell.Element, widths.GetRange(cell.Column, cell.ColumnCount).Sum() * factor);
            }
        }
    }

    private static double? Read(Element element)
    {
        return Parse(StyleText.Find(element, PropertyName) ?? element.GetAttribute(HtmlAttribute.Width));
    }

    private static double? Parse(string? text)
    {
        return text?.Trim() is { Length: > 1 } value
            && value[^1] == Unit
            && double.TryParse(value.AsSpan(0, value.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var percentage)
            ? percentage
            : null;
    }

    // Only changes widths that are in percent already.
    private static void Write(Element element, double percentage)
    {
        const int Digits = 2;
        var text = double.Round(percentage, Digits).ToString(CultureInfo.InvariantCulture) + Unit;
        if (Parse(StyleText.Find(element, PropertyName)) is not null)
        {
            StyleText.Set(element, PropertyName, text);
        }

        if (Parse(element.GetAttribute(HtmlAttribute.Width)) is not null)
        {
            element.SetAttribute(HtmlAttribute.Width, text);
        }
    }
}
