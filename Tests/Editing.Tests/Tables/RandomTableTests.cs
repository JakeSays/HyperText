using System;
using System.Collections.Generic;
using System.Text;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Tables;
using Xunit;

namespace Std.Html.Editing.Tests.Tables;

// Changes tables with random cells across several rows and columns, and compares the places of all cells before and after.
public sealed class RandomTableTests
{
    private const int MaximumSize = 5;

    // The letter of an empty place, or of a cell that a command has added
    private const char NoCell = ' ';

    [Fact]
    public void CellsKeepTheirPlaces()
    {
        const int Count = 1000;
        for (var seed = 0; seed < Count; seed++)
        {
            var random = new Random(seed);
            var markup = CreateMarkup(random);
            using var message = new EditedMessage(markup);
            var table = (TableElement)message.Body.FirstElementChild!;
            var grid = new TableGrid(table);
            var cell = grid.Cells[random.Next(grid.Cells.Count)];
            message.Document.Selection.Collapse(cell.Element.FirstChild!, 0);
            CheckInsertion(message, markup, cell, random.Next(2) == 0);
            CheckDeletion(message, markup, cell);
        }
    }

    private static void CheckInsertion(EditedMessage message, string markup, GridCell cell, bool isAfter)
    {
        var table = (TableElement)message.Body.FirstElementChild!;
        var rows = Describe(new TableGrid(table));
        message.Editor.Execute(isAfter ? EditCommands.InsertRowBelow : EditCommands.InsertRowAbove);
        var newRow = isAfter
            ? cell.RowEnd
            : cell.Row;
        var changedRows = Describe(new TableGrid(table));
        Assert.Equal(rows.Count + 1, changedRows.Count);
        changedRows.RemoveAt(newRow);
        AssertEqual(rows, changedRows, markup);
        message.Editor.Execute(EditCommands.Undo);

        message.Editor.Execute(isAfter ? EditCommands.InsertColumnAfter : EditCommands.InsertColumnBefore);
        var newColumn = isAfter
            ? cell.ColumnEnd
            : cell.Column;
        changedRows = Describe(new TableGrid(table));
        for (var i = 0; i < changedRows.Count; i++)
        {
            Assert.True(changedRows[i].Length == rows[i].Length + 1, markup);
            changedRows[i] = changedRows[i].Remove(newColumn, 1);
        }

        AssertEqual(rows, changedRows, markup);
        message.Editor.Execute(EditCommands.Undo);
        AssertEqual(rows, Describe(new TableGrid(table)), markup);
    }

    private static void CheckDeletion(EditedMessage message, string markup, GridCell cell)
    {
        var table = (TableElement)message.Body.FirstElementChild!;
        var rows = Describe(new TableGrid(table));
        message.Editor.Execute(EditCommands.DeleteRows);
        var expected = new List<string>(rows);
        expected.RemoveRange(cell.Row, cell.RowCount);
        AssertRemains(message, table, expected, markup);
        message.Editor.Execute(EditCommands.Undo);

        message.Editor.Execute(EditCommands.DeleteColumns);
        expected = rows.ConvertAll(row => row.Remove(cell.Column, cell.ColumnCount));
        AssertRemains(message, table, expected, markup);
    }

    private static void AssertRemains(EditedMessage message, TableElement table, List<string> expected, string markup)
    {
        if (expected.Count == 0 || expected[0].Length == 0)
        {
            Assert.False(message.Body.Contains(table), markup);
            return;
        }

        AssertEqual(expected, Describe(new TableGrid(table)), markup);
    }

    private static void AssertEqual(List<string> expected, List<string> actual, string markup)
    {
        var expectedText = string.Join('\n', expected);
        var actualText = string.Join('\n', actual);
        Assert.True(expectedText == actualText, $"{markup}\nhas\n{expectedText}\nand not\n{actualText}");
    }

    // The letter of the cell at each place
    private static List<string> Describe(TableGrid grid)
    {
        var rows = new List<string>();
        for (var row = 0; row < grid.Rows.Count; row++)
        {
            var line = new StringBuilder();
            for (var column = 0; column < grid.ColumnCount; column++)
            {
                var text = grid.FindCell(row, column)?.Element.TextContent;
                line.Append(string.IsNullOrEmpty(text) ? NoCell : text[0]);
            }

            rows.Add(line.ToString());
        }

        return rows;
    }

    // Every place belongs to exactly one cell. Each cell contains another letter.
    private static string CreateMarkup(Random random)
    {
        var rowCount = 1 + random.Next(MaximumSize);
        var columnCount = 1 + random.Next(MaximumSize);
        var isUsed = new bool[rowCount, columnCount];
        var letter = 'A';
        var markup = new StringBuilder("<table><tbody>");
        for (var row = 0; row < rowCount; row++)
        {
            markup.Append("<tr>");
            for (var column = 0; column < columnCount; column++)
            {
                if (isUsed[row, column])
                {
                    continue;
                }

                var width = 1;
                while (column + width < columnCount && !isUsed[row, column + width] && random.Next(3) == 0)
                {
                    width++;
                }

                var height = 1;
                while (row + height < rowCount && random.Next(3) == 0)
                {
                    height++;
                }

                for (var y = row; y < row + height; y++)
                {
                    for (var x = column; x < column + width; x++)
                    {
                        isUsed[y, x] = true;
                    }
                }

                markup.Append($"<td rowspan=\"{height}\" colspan=\"{width}\">{letter}</td>");
                letter++;
            }

            markup.Append("</tr>");
        }

        return markup.Append("</tbody></table><p>[]</p>").ToString();
    }
}
