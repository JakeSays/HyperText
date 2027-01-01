using System;
using System.Threading.Tasks;
using Avalonia.Input;
using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// Changing the widths of columns and selecting cells with the mouse. In most tests, each cell is
// 100 px wide and 40 px high.
public sealed class TableEditingTests
{
    // The margin of the message around the table
    private const int Margin = 8;

    // The place of the line between the two columns, and of the one after them
    private const int FirstLine = Margin + 100;
    private const int LastLine = Margin + 199;

    private const int FirstRow = Margin + 20;
    private const int SecondRow = Margin + 60;

    [Fact]
    public Task MovesLineBetweenColumns()
    {
        return EditorWindow.Run(CreateTable(100, 100), static window =>
        {
            window.Drag(FirstLine, FirstRow, FirstLine + 30, FirstRow + 5);
            Assert.Equal(CreateTable(130, 70), window.Markup);
            Assert.True(window.Editor.Execute(EditCommands.Undo));
            Assert.Equal(CreateTable(100, 100), window.Markup);
            Assert.False(window.Editor.CanExecute(EditCommands.Undo));
        });
    }

    // The other columns keep their widths.
    [Fact]
    public Task MovesLineAfterLastColumn()
    {
        return EditorWindow.Run(CreateTable(100, 100), static window =>
        {
            window.Drag(LastLine, FirstRow, LastLine + 50, FirstRow);
            Assert.Equal(CreateTable(100, 150), window.Markup);
        });
    }

    // In a table from right to left, the first column is on the right.
    [Fact]
    public Task MovesLineFromRightToLeft()
    {
        const int LineFromRight = 500 - Margin - 100;
        return EditorWindow.Run($"<div dir=\"rtl\">{CreateTable(100, 100)}</div>", static window =>
        {
            window.Drag(LineFromRight, FirstRow, LineFromRight - 30, FirstRow);
            Assert.Equal($"<div dir=\"rtl\">{CreateTable(130, 70)}</div>", window.Markup);
        });
    }

    // The columns stay visible.
    [Theory]
    [InlineData(5, 10, 190)]
    [InlineData(300, 190, 10)]
    public Task KeepsSmallestWidth(int end, int first, int second)
    {
        return EditorWindow.Run(CreateTable(100, 100), window =>
        {
            window.Drag(FirstLine, FirstRow, end, FirstRow);
            Assert.Equal(CreateTable(first, second), window.Markup);
        });
    }

    [Theory]
    // Columns that depend on the width of the message still do so.
    [InlineData(
        "<table style=\"width: 100%; border-spacing: 0\"><tbody><tr><td style=\"width: 25%\">a</td><td style=\"width: 75%\">b</td></tr></tbody></table>",
        "<table style=\"width: 100%; border-spacing: 0\"><tbody><tr><td style=\"width: 50%\">a</td><td style=\"width: 50%\">b</td></tr></tbody></table>")]
    [InlineData(
        "<table width=\"100%\" cellspacing=\"0\"><tbody><tr><td width=\"25%\">a</td><td width=\"75%\">b</td></tr></tbody></table>",
        "<table width=\"100%\" cellspacing=\"0\"><tbody><tr><td width=\"50%\">a</td><td width=\"50%\">b</td></tr></tbody></table>")]
    // Only one cell of each column needs a width.
    [InlineData(
        "<table style=\"width: 100%; border-spacing: 0; table-layout: fixed\"><colgroup><col width=\"25%\"><col></colgroup><tbody>"
        + "<tr><td>a</td><td>b</td></tr><tr><td>c</td><td>d</td></tr></tbody></table>",
        "<table style=\"width: 100%; border-spacing: 0; table-layout: fixed\"><colgroup><col width=\"50%\"><col style=\"width: 50%\"></colgroup><tbody>"
        + "<tr><td style=\"width: 50%\">a</td><td style=\"width: 50%\">b</td></tr><tr><td>c</td><td>d</td></tr></tbody></table>")]
    public Task KeepsUnits(string markup, string expected)
    {
        // A quarter of the width of the message
        const int Quarter = (500 - Margin - Margin) / 4;
        return EditorWindow.Run(markup, window =>
        {
            window.Drag(Margin + Quarter, Margin + 10, Margin + Quarter + Quarter, Margin + 10);
            Assert.Equal(expected, window.Markup);
        });
    }

    // In a table with fixed widths, only its first row and the elements for the columns matter.
    [Fact]
    public Task CreatesColumnElements()
    {
        const string Start = "<table style=\"width: 200px; border-spacing: 0; table-layout: fixed\">";
        const string End = "<tbody><tr><td colspan=\"2\">a</td></tr><tr><td{0}>b</td><td{1}>c</td></tr></tbody></table>";
        return EditorWindow.Run(Start + string.Format(End, "", ""), static window =>
        {
            window.Drag(FirstLine, Margin + 30, FirstLine + 20, Margin + 30);
            Assert.StartsWith(Start + "<colgroup><col style=\"width: 120px\"><col style=\"width: 80px\"></colgroup>", window.Markup);
        });
    }

    // A merged cell only has lines at its edges.
    [Fact]
    public Task DoesNotFindLineInMergedCell()
    {
        const string Markup =
            "<table style=\"border-spacing: 0\"><tbody>"
            + "<tr><td colspan=\"2\" style=\"height: 40px; padding: 0\">a</td></tr>"
            + "<tr><td style=\"width: 100px; height: 40px; padding: 0\">b</td><td style=\"width: 100px; height: 40px; padding: 0\">c</td></tr>"
            + "</tbody></table>";
        return EditorWindow.Run(Markup, static window =>
        {
            window.Drag(FirstLine, FirstRow, FirstLine + 30, FirstRow);
            Assert.Equal(Markup, window.Markup);
            window.Drag(FirstLine, SecondRow, FirstLine + 30, SecondRow);
            Assert.Contains("width: 130px; height: 40px; padding: 0\">b", window.Markup);
        });
    }

    [Fact]
    public Task ShowsLineUnderMouse()
    {
        return EditorWindow.Run(CreateTable(100, 100), static window =>
        {
            window.MoveMouse(FirstLine + 1, FirstRow);
            Assert.Equal(new Cursor(StandardCursorType.SizeWestEast).ToString(), window.Editor.Cursor?.ToString());
            window.MoveMouse(FirstLine / 2, FirstRow);
            Assert.Equal(new Cursor(StandardCursorType.Ibeam).ToString(), window.Editor.Cursor?.ToString());
        });
    }

    // The mark covers whole cells, and only the selected ones disappear.
    [Fact]
    public Task SelectsRectangle()
    {
        return EditorWindow.Run(CreateTable(100, 100), static async window =>
        {
            window.Drag(Margin + 30, FirstRow, Margin + 31, SecondRow);
            Assert.Equal("a\nc", window.Editor.SelectedText.ReplaceLineEndings("\n"));
            Assert.NotEqual(window.FindPixel(LastLine - 10, FirstRow), window.FindPixel(FirstLine - 10, FirstRow));
            Assert.Equal(window.FindPixel(FirstLine - 10, SecondRow), window.FindPixel(FirstLine - 10, FirstRow));
            await window.Editor.Cut();
            Assert.Equal(CreateTable(100, 100).Replace("a<", "<br><").Replace("c<", "<br><"), window.Markup);
            await window.Editor.Paste();
            Assert.Contains("<table", window.Markup[1..]);
            Assert.DoesNotContain("b", window.Markup[(window.Markup.IndexOf(">a<", StringComparison.Ordinal) + 1)..window.Markup.IndexOf(">c<", StringComparison.Ordinal)]);
        });
    }

    [Fact]
    public Task MergesSelectedCells()
    {
        return EditorWindow.Run(CreateTable(100, 100), static window =>
        {
            window.Drag(Margin + 30, FirstRow, Margin + 31, SecondRow);
            Assert.True(window.Editor.Execute(EditCommands.MergeCells));
            Assert.Contains("rowspan=\"2\"", window.Markup);
            Assert.True(window.Editor.Execute(EditCommands.UnmergeCells));
            Assert.DoesNotContain("rowspan", window.Markup);
        });
    }

    // The selection starts at the caret of a new message, which begins with the table. The last
    // cell is selected as a whole.
    [Fact]
    public Task MergesCellsSelectedWithKeys()
    {
        const string LastRow = "<tr><td>Three</td><td>Four</td></tr>";
        return EditorWindow.Run($"<table><tbody><tr><td>One</td><td>Two</td></tr>{LastRow}</tbody></table>", static window =>
        {
            const int KeyCount = 5;
            for (var i = 0; i < KeyCount; i++)
            {
                window.Press(Key.Right, KeyModifiers.Shift);
            }

            Assert.Equal("One\tTwo", window.Editor.SelectedText);
            Assert.True(window.Editor.Execute(EditCommands.MergeCells));
            Assert.Contains("colspan=\"2\"", window.Markup);
        });
    }

    private static string CreateTable(int firstWidth, int secondWidth)
    {
        return "<table style=\"border-spacing: 0\"><tbody>"
            + $"<tr>{CreateCell(firstWidth, "a")}{CreateCell(secondWidth, "b")}</tr>"
            + $"<tr>{CreateCell(firstWidth, "c")}{CreateCell(secondWidth, "d")}</tr>"
            + "</tbody></table>";
    }

    private static string CreateCell(int width, string text)
    {
        return $"<td style=\"width: {width}px; height: 40px; padding: 0\">{text}</td>";
    }
}
