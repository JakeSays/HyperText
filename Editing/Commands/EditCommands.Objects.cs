using System;
using System.Drawing;
using System.Globalization;
using Std.Html.Dom;
using Std.Html.Editing.Formats;
using Std.Html.Editing.Images;
using Std.Html.Editing.Tables;

namespace Std.Html.Editing.Commands;

// Pictures and tables
public static partial class EditCommands
{
    /// <summary>Adds an empty row above the selected cells.</summary>
    public static EditCommand InsertRowAbove { get; } = new TableCommand(static table => table.InsertRow(false));

    /// <summary>Adds an empty row below the selected cells.</summary>
    public static EditCommand InsertRowBelow { get; } = new TableCommand(static table => table.InsertRow(true));

    /// <summary>Adds an empty column before the selected cells. This is on the left, except in tables from right to left.</summary>
    public static EditCommand InsertColumnBefore { get; } = new TableCommand(static table => table.InsertColumn(false));

    /// <summary>Adds an empty column after the selected cells. This is on the right, except in tables from right to left.</summary>
    public static EditCommand InsertColumnAfter { get; } = new TableCommand(static table => table.InsertColumn(true));

    /// <summary>Deletes all rows with selected cells. If these are all rows, the table disappears.</summary>
    public static EditCommand DeleteRows { get; } = new TableCommand(static table => table.DeleteRows());

    /// <summary>Deletes all columns with selected cells. If these are all columns, the table disappears.</summary>
    public static EditCommand DeleteColumns { get; } = new TableCommand(static table => table.DeleteColumns());

    /// <summary>Deletes the table with the caret.</summary>
    public static EditCommand DeleteTable { get; } = new TableCommand(static table => table.DeleteTable());

    /// <summary>Selects the content of the next cell, as the Tab key does. After the last cell, the table gets another row.</summary>
    public static EditCommand SelectNextCell { get; } = new TableCommand(static table => table.SelectNeighbor(true));

    /// <summary>Selects the content of the previous cell. In the first cell, nothing happens.</summary>
    public static EditCommand SelectPreviousCell { get; } = new TableCommand(static table => table.SelectNeighbor(false));

    /// <summary>Replaces the selection by a table with empty cells.</summary>
    /// <param name="rowCount">The number of rows.</param>
    /// <param name="columnCount">The number of columns.</param>
    /// <returns>The command.</returns>
    public static EditCommand InsertTable(int rowCount, int columnCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rowCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columnCount);
        return new InsertTableCommand(rowCount, columnCount);
    }

    /// <summary>Changes the color behind the content of the selected cells.</summary>
    /// <param name="color">The color, or null to remove it.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetCellBackground(Color? color)
    {
        var value = color is { } usedColor
            ? ColorText.Format(usedColor)
            : null;
        return new TableCommand(cells => cells.SetBackground(value));
    }

    /// <summary>Changes the lines around the selected cells.</summary>
    /// <param name="color">The color, or null to remove the lines.</param>
    /// <param name="width">The width of the lines in pixels.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetCellBorder(Color? color, double width = 1)
    {
        var border = CreateBorder(color, width);
        return new TableCommand(cells => cells.SetCellBorder(border));
    }

    /// <summary>Changes the lines around the table and around all of its cells.</summary>
    /// <param name="color">The color, or null to remove the lines.</param>
    /// <param name="width">The width of the lines in pixels.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetTableBorder(Color? color, double width = 1)
    {
        var border = CreateBorder(color, width);
        return new TableCommand(cells => cells.SetTableBorder(border));
    }

    /// <summary>Changes the size of the selected picture. The file stays the same.</summary>
    /// <param name="width">The width in pixels, or null if it follows from the height and the proportions of the file.</param>
    /// <param name="height">The height in pixels, or null if it follows from the width and the proportions of the file.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetImageSize(double? width, double? height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width ?? 1, nameof(width));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height ?? 1, nameof(height));
        return new ImageCommand(image => ImageSize.Set(image, width, height));
    }

    /// <summary>Describes the selected picture for readers who cannot see it.</summary>
    /// <param name="text">The description. If it is empty, the picture is only a decoration.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetAlternativeText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new ImageCommand(image => image.SetAttribute(HtmlAttribute.Alt, text));
    }

    private static string CreateBorder(Color? color, double width)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        return color is { } usedColor
            ? $"{width.ToString(CultureInfo.InvariantCulture)}px solid {ColorText.Format(usedColor)}"
            : CellFormatter.NoBorder;
    }
}
