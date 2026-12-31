using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Tables;
using Xunit;

namespace HyperText.Editing.Tests.Tables;

// Changes tables with random cells across several rows and columns, and compares the places of all
// cells before and after.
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

    // Merged cells cover the whole rectangle, and all other cells stay where they are.
    [Fact]
    public void MergesCells()
    {
        const int Count = 1000;
        for (var seed = 0; seed < Count; seed++)
        {
            var random = new Random(seed);
            var markup = CreateMarkup(random);
            using var message = new EditedMessage(markup);
            var table = (TableElement)message.Body.FirstElementChild!;
            var grid = new TableGrid(table);
            var first = grid.Cells[random.Next(grid.Cells.Count)];
            var second = grid.Cells[random.Next(grid.Cells.Count)];
            message.Document.Selection.SetBaseAndExtent(first.Element.FirstChild!, 0, second.Element.FirstChild!, 1);
            if (first == second)
            {
                Assert.False(EditCommands.MergeCells.CanExecute(message.Editor));
                continue;
            }

            var range = message.Editor.Session.FindCells()!;
            var rows = Describe(grid).ConvertAll(static row => row.ToCharArray());
            for (var row = range.FirstRow; row < range.RowEnd; row++)
            {
                rows[row].AsSpan(range.FirstColumn, range.ColumnEnd - range.FirstColumn).Fill(range.Cells[0].Element.TextContent![0]);
            }

            RemoveRepeatedRows(rows, range.FirstRow, range.RowEnd);
            RemoveRepeatedColumns(rows, range.FirstColumn, range.ColumnEnd);
            message.Editor.Execute(EditCommands.MergeCells);
            AssertEqual(rows.ConvertAll(static row => new string(row)), Describe(new TableGrid(table)), markup);
            Assert.All(new TableGrid(table).Cells, static cell => Assert.Equal(cell.Element.RowSpan, cell.RowCount));
        }
    }

    // The parts are at the place of the old cell, and all other cells only become larger.
    [Fact]
    public void SplitsCells()
    {
        const int Count = 1000;
        const int MaximumPartCount = 4;
        for (var seed = 0; seed < Count; seed++)
        {
            var random = new Random(seed);
            var markup = CreateMarkup(random);
            using var message = new EditedMessage(markup);
            var table = (TableElement)message.Body.FirstElementChild!;
            var grid = new TableGrid(table);
            var cell = grid.Cells[random.Next(grid.Cells.Count)];
            var rowCount = 1 + random.Next(MaximumPartCount);
            var columnCount = 1 + random.Next(MaximumPartCount);
            message.Document.Selection.Collapse(cell.Element.FirstChild!, 0);
            message.Editor.Execute(EditCommands.SplitCells(rowCount, columnCount));

            var newRowCount = int.Max(0, rowCount - cell.RowCount);
            var newColumnCount = int.Max(0, columnCount - cell.ColumnCount);
            var newGrid = new TableGrid(table);
            var rows = Describe(newGrid);
            Assert.Equal(grid.Cells.Count + (rowCount * columnCount) - 1, newGrid.Cells.Count);
            Assert.Equal(grid.Rows.Count + newRowCount, rows.Count);
            Assert.Equal(grid.ColumnCount + newColumnCount, newGrid.ColumnCount);
            Assert.Equal(newGrid.Rows.Count * newGrid.ColumnCount, newGrid.Cells.Sum(static part => part.RowCount * part.ColumnCount));
            rows.RemoveRange(cell.RowEnd, newRowCount);
            rows = rows.ConvertAll(row => row.Remove(cell.ColumnEnd, newColumnCount));
            AssertEqual(Describe(grid).ConvertAll(Clear), rows.ConvertAll(Clear), markup);

            string Clear(string row)
            {
                return row.Replace(cell.Element.TextContent![0], NoCell);
            }
        }
    }

    // These tables do not have empty places. If all cells of a row start above it, the row has the
    // same letters as the one above.
    private static void RemoveRepeatedRows(List<char[]> rows, int start, int end)
    {
        for (var row = end - 1; row > start; row--)
        {
            if (rows[row].SequenceEqual(rows[row - 1]))
            {
                rows.RemoveAt(row);
            }
        }
    }

    private static void RemoveRepeatedColumns(List<char[]> rows, int start, int end)
    {
        for (var column = end - 1; column > start; column--)
        {
            if (rows.TrueForAll(row => row[column] == row[column - 1]))
            {
                for (var row = 0; row < rows.Count; row++)
                {
                    rows[row] = [.. rows[row][..column], .. rows[row][(column + 1)..]];
                }
            }
        }
    }

    private static void CheckInsertion(EditedMessage message, string markup, GridCell cell, bool isAfter)
    {
        var table = (TableElement)message.Body.FirstElementChild!;
        var rows = Describe(new TableGrid(table));
        var rowCommand = isAfter
            ? EditCommands.InsertRowBelow
            : EditCommands.InsertRowAbove;
        message.Editor.Execute(rowCommand);
        var newRow = isAfter
            ? cell.RowEnd
            : cell.Row;
        var changedRows = Describe(new TableGrid(table));
        Assert.Equal(rows.Count + 1, changedRows.Count);
        changedRows.RemoveAt(newRow);
        AssertEqual(rows, changedRows, markup);
        message.Editor.Execute(EditCommands.Undo);

        var columnCommand = isAfter
            ? EditCommands.InsertColumnAfter
            : EditCommands.InsertColumnBefore;
        message.Editor.Execute(columnCommand);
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
                var letter = string.IsNullOrEmpty(text)
                    ? NoCell
                    : text[0];
                line.Append(letter);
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
