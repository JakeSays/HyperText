using System.Drawing;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.State;
using Xunit;

namespace HyperText.Editing.Tests.Tables;

public sealed class TableCommandTests
{
    private const string EmptyCells =
        "<table cellspacing=\"0\" cellpadding=\"4\" style=\"border-collapse: collapse; width: 100%\"><tbody>"
        + "<tr><td style=\"border: 1px solid #a0a0a0; padding: 4px; vertical-align: top; width: 50%\">[]<br></td>"
        + "<td style=\"border: 1px solid #a0a0a0; padding: 4px; vertical-align: top; width: 50%\"><br></td></tr></tbody></table>";

    [Theory]
    [InlineData("<p>a[]b</p>", "<p>a</p>" + EmptyCells + "<p>b</p>")]
    [InlineData("<p>a[]</p>", "<p>a</p>" + EmptyCells + "<p><br></p>")]
    [InlineData("<p>[a]</p>", EmptyCells + "<p><br></p>")]
    [InlineData("[]", EmptyCells + "<div><br></div>")]
    [InlineData("<pre>a[]b</pre>", "<pre>a</pre>" + EmptyCells + "<pre>b</pre>")]
    [InlineData("<pre>a\nb[]\n\nc</pre>", "<pre>a\nb</pre>" + EmptyCells + "<pre><br>\nc</pre>")]
    public void InsertsTable(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertTable(1, 2));
    }

    [Theory]
    [InlineData("<tr><td>a[]</td><td>b</td></tr>", "<tr><td>a</td><td>b</td></tr><tr><td>[]<br></td><td><br></td></tr>")]
    [InlineData("<tr><td>a</td><td>b[]</td></tr>", "<tr><td>a</td><td>b</td></tr><tr><td><br></td><td>[]<br></td></tr>")]
    // The new cells look like the old ones.
    [InlineData(
        "<tr class=\"r\"><td id=\"x\" style=\"color: red\"><p class=\"p\"><b>a</b>[]</p></td><td><a href=\"x\">b</a></td></tr>",
        "<tr class=\"r\"><td id=\"x\" style=\"color: red\"><p class=\"p\"><b>a</b></p></td><td><a href=\"x\">b</a></td></tr>"
        + "<tr class=\"r\"><td style=\"color: red\"><p class=\"p\"><b>[]<br></b></p></td><td><br></td></tr>")]
    // A cell that continues below becomes larger.
    [InlineData(
        "<tr><td rowspan=\"2\">a</td><td>b[]</td></tr><tr><td>c</td></tr>",
        "<tr><td rowspan=\"3\">a</td><td>b</td></tr><tr><td>[]<br></td></tr><tr><td>c</td></tr>")]
    [InlineData(
        "<tr><td colspan=\"2\">a[]</td></tr><tr><td>b</td><td>c</td></tr>",
        "<tr><td colspan=\"2\">a</td></tr><tr><td colspan=\"2\">[]<br></td></tr><tr><td>b</td><td>c</td></tr>")]
    // The row after headings is a normal one.
    [InlineData("<tr><th>a[]</th></tr><tr><td>b</td></tr>", "<tr><th>a</th></tr><tr><td>[]<br></td></tr><tr><td>b</td></tr>")]
    public void InsertsRowBelow(string rows, string expected)
    {
        Check(rows, expected, EditCommands.InsertRowBelow);
    }

    [Theory]
    [InlineData("<tr><td>a[]</td></tr>", "<tr><td>[]<br></td></tr><tr><td>a</td></tr>")]
    [InlineData(
        "<tr><td rowspan=\"2\">a</td><td>b</td></tr><tr><td>c[]</td></tr>",
        "<tr><td rowspan=\"3\">a</td><td>b</td></tr><tr><td>[]<br></td></tr><tr><td>c</td></tr>")]
    [InlineData("<tr><td>a</td></tr><tr><td>b[</td></tr><tr><td>c]</td></tr>", "<tr><td>a</td></tr><tr><td>[]<br></td></tr><tr><td>b</td></tr><tr><td>c</td></tr>")]
    public void InsertsRowAbove(string rows, string expected)
    {
        Check(rows, expected, EditCommands.InsertRowAbove);
    }

    [Theory]
    [InlineData("<tr><td>a[]</td><td>b</td></tr><tr><td>c</td></tr>", "<tr><td>a</td><td>[]<br></td><td>b</td></tr><tr><td>c</td><td><br></td></tr>")]
    [InlineData(
        "<tr><td colspan=\"2\">a</td></tr><tr><td>b[]</td><td>c</td></tr>",
        "<tr><td colspan=\"3\">a</td></tr><tr><td>b</td><td>[]<br></td><td>c</td></tr>")]
    [InlineData(
        "<tr><td rowspan=\"2\">a[]</td><td>b</td></tr><tr><td>c</td></tr>",
        "<tr><td rowspan=\"2\">a</td><td rowspan=\"2\">[]<br></td><td>b</td></tr><tr><td>c</td></tr>")]
    // The widths in percent still fill the table, and all others stay.
    [InlineData(
        "<tr><td style=\"width: 50%\">a[]</td><td width=\"50%\">b</td></tr>",
        "<tr><td style=\"width: 33.33%\">a</td><td style=\"width: 33.33%\">[]<br></td><td width=\"33.33%\">b</td></tr>")]
    [InlineData("<tr><td width=\"50\">a[]</td></tr>", "<tr><td width=\"50\">a</td><td width=\"50\">[]<br></td></tr>")]
    public void InsertsColumnAfter(string rows, string expected)
    {
        Check(rows, expected, EditCommands.InsertColumnAfter);
    }

    [Theory]
    [InlineData("<tr><td>a[]</td><td>b</td></tr>", "<tr><td>[]<br></td><td>a</td><td>b</td></tr>")]
    [InlineData("<tr><td>a</td><td>b[]</td></tr>", "<tr><td>a</td><td>[]<br></td><td>b</td></tr>")]
    public void InsertsColumnBefore(string rows, string expected)
    {
        Check(rows, expected, EditCommands.InsertColumnBefore);
    }

    [Theory]
    [InlineData("<tr><td>a[]</td></tr><tr><td>b</td></tr>", "<tr><td>[]b</td></tr>")]
    [InlineData("<tr><td>a</td></tr><tr><td>b[]</td></tr>", "<tr><td>[]a</td></tr>")]
    [InlineData(
        "<tr><td rowspan=\"2\">a</td><td>b</td></tr><tr><td>c[]</td></tr>",
        "<tr><td>a</td><td>[]b</td></tr>")]
    // The rest of a deleted cell moves down.
    [InlineData(
        "<tr><td>a[]</td><td rowspan=\"3\">b</td><td>c</td></tr><tr><td>d</td><td>e</td></tr><tr><td>f</td><td>g</td></tr>",
        "<tr><td>[]d</td><td rowspan=\"2\">b</td><td>e</td></tr><tr><td>f</td><td>g</td></tr>")]
    [InlineData("<tr><td>a[</td></tr><tr><td>b]</td></tr><tr><td>c</td></tr>", "<tr><td>[]c</td></tr>")]
    public void DeletesRows(string rows, string expected)
    {
        Check(rows, expected, EditCommands.DeleteRows);
    }

    [Theory]
    [InlineData("<tr><td>a[]</td><td>b</td></tr><tr><td>c</td><td>d</td></tr>", "<tr><td>[]b</td></tr><tr><td>d</td></tr>")]
    [InlineData("<tr><td colspan=\"2\">a</td></tr><tr><td>b</td><td>c[]</td></tr>", "<tr><td>a</td></tr><tr><td>[]b</td></tr>")]
    [InlineData(
        "<tr><td width=\"20%\">a[]</td><td width=\"30%\">b</td><td width=\"50%\">c</td></tr>",
        "<tr><td width=\"37.5%\">[]b</td><td width=\"62.5%\">c</td></tr>")]
    public void DeletesColumns(string rows, string expected)
    {
        Check(rows, expected, EditCommands.DeleteColumns);
    }

    // The elements for the columns have to fit the cells.
    [Theory]
    [InlineData("<colgroup><col class=\"a\"><col class=\"b\"></colgroup>", "<colgroup><col class=\"a\"><col class=\"a\"><col class=\"b\"></colgroup>")]
    [InlineData("<colgroup><col span=\"2\"></colgroup>", "<colgroup><col span=\"3\"></colgroup>")]
    [InlineData("<colgroup span=\"2\"></colgroup>", "<colgroup span=\"3\"></colgroup>")]
    public void ChangesColumnElements(string columns, string expected)
    {
        const string Rows = "<tbody><tr><td>a[]</td><td>b</td></tr></tbody></table>";
        EditedMessage.Check(
            "<table>" + columns + Rows,
            "<table>" + expected + "<tbody><tr><td>a</td><td>[]<br></td><td>b</td></tr></tbody></table>",
            EditCommands.InsertColumnAfter);
        EditedMessage.Check(
            "<table>" + columns + Rows,
            "<table>" + columns + "<tbody><tr><td>[]<br></td><td>b</td></tr></tbody></table>",
            EditCommands.InsertColumnAfter,
            EditCommands.SelectPreviousCell,
            EditCommands.DeleteColumns);
    }

    [Theory]
    [InlineData("<p>a</p><table><tbody><tr><td>b[]</td></tr></tbody></table><p>c</p>", "<p>a</p><p>[]c</p>")]
    [InlineData("a<table><tbody><tr><td>b[]</td></tr></tbody></table>c", "a<br>[]c")]
    [InlineData("<p>a</p><table><tbody><tr><td>b[]</td></tr></tbody></table>", "<p>a[]</p>")]
    [InlineData("<table><tbody><tr><td>b[]</td></tr></tbody></table>", "<div>[]<br></div>")]
    [InlineData(
        "<table><tbody><tr><td>a<table><tbody><tr><td>b[]</td></tr></tbody></table></td></tr></tbody></table>",
        "<table><tbody><tr><td>a[]</td></tr></tbody></table>")]
    public void DeletesTable(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.DeleteTable);
        EditedMessage.Check(markup, expected, EditCommands.DeleteRows);
        EditedMessage.Check(markup, expected, EditCommands.DeleteColumns);
    }

    [Theory]
    [InlineData("<tr><td>a[]</td><td>b<br>c</td></tr>", "<tr><td>a</td><td>[b<br>c]</td></tr>")]
    [InlineData("<tr><td>a[]</td></tr><tr><td><br></td></tr>", "<tr><td>a</td></tr><tr><td>[]<br></td></tr>")]
    [InlineData("<tr><td>a</td><td>b[]</td></tr>", "<tr><td>a</td><td>b</td></tr><tr><td>[]<br></td><td><br></td></tr>")]
    public void SelectsNextCell(string rows, string expected)
    {
        Check(rows, expected, EditCommands.SelectNextCell);
    }

    [Theory]
    [InlineData("<tr><td>a</td><td>b[]</td></tr>", "<tr><td>[a]</td><td>b</td></tr>")]
    [InlineData("<tr><td>a[]</td><td>b</td></tr>", "<tr><td>a[]</td><td>b</td></tr>")]
    public void SelectsPreviousCell(string rows, string expected)
    {
        Check(rows, expected, EditCommands.SelectPreviousCell);
    }

    [Theory]
    [InlineData("<tr><td>a[</td><td>b]</td><td>c</td></tr>", "<tr><td style=\"background-color: #ff0000\">a[</td><td style=\"background-color: #ff0000\">b]</td><td>c</td></tr>")]
    [InlineData("<tr><td bgcolor=\"blue\" style=\"background: url(x) blue\">a[]</td></tr>", "<tr><td style=\"background: url(x) blue; background-color: #ff0000\">a[]</td></tr>")]
    public void SetsBackground(string rows, string expected)
    {
        Check(rows, expected, EditCommands.SetCellBackground(Color.Red));
    }

    [Theory]
    [InlineData("<tr><td bgcolor=\"blue\" style=\"background-color: red\">a[]</td></tr>", "<tr><td>a[]</td></tr>")]
    public void RemovesBackground(string rows, string expected)
    {
        Check(rows, expected, EditCommands.SetCellBackground(null));
    }

    [Theory]
    [InlineData(
        "<tr><td style=\"border-top: 0; color: red; border: 2px dotted blue\">a[]</td><td>b</td></tr>",
        "<tr><td style=\"color: red; border: 1px solid #ff0000\">a[]</td><td>b</td></tr>")]
    public void SetsBorder(string rows, string expected)
    {
        Check(rows, expected, EditCommands.SetCellBorder(Color.Red));
    }

    // The neighbors have the same line, so they need the same border there.
    [Fact]
    public void RemovesSharedBorder()
    {
        EditedMessage.Check(
            "<table style=\"border-collapse: collapse\"><tbody><tr><td style=\"border: 1px solid red\">a</td><td>b[]</td></tr></tbody></table>",
            "<table style=\"border-collapse: collapse\"><tbody><tr><td style=\"border: 1px solid red; border-right: none\">a</td><td style=\"border: none\">b[]</td></tr></tbody></table>",
            EditCommands.SetCellBorder(null));
    }

    [Fact]
    public void SetsBorderOfTable()
    {
        EditedMessage.Check(
            "<table border=\"1\"><tbody><tr><td>a</td><td>b[]</td></tr></tbody></table>",
            "<table style=\"border: 1px solid #ff0000; border-collapse: collapse\"><tbody><tr><td style=\"border: 1px solid #ff0000\">a</td><td style=\"border: 1px solid #ff0000\">b[]</td></tr></tbody></table>",
            EditCommands.SetTableBorder(Color.Red));
    }

    // This is the only way to write something before the table.
    [Theory]
    [InlineData("<table><tbody><tr><td>[]a</td></tr></tbody></table>", "<div>[]<br></div><table><tbody><tr><td>a</td></tr></tbody></table>")]
    [InlineData("<p>b</p><table><tbody><tr><td>[]a</td></tr></tbody></table>", "<p>b</p><table><tbody><tr><td><div><br></div>[]a</td></tr></tbody></table>")]
    public void EnterMakesRoomBeforeTable(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertParagraph);
    }

    [Fact]
    public void StateDescribesCells()
    {
        using var message = new EditedMessage("<table><tbody><tr><td bgcolor=\"red\" style=\"border: 1px solid\">a[]</td><td>b</td></tr></tbody></table><p>c</p>");
        var state = new EditorState(message.Editor).Table!;
        Assert.Equal(Color.FromArgb(255, 0, 0), state.CellBackground);
        Assert.Equal(FormatState.On, state.Border);
        message.Editor.Execute(EditCommands.SelectNextCell);
        state = new EditorState(message.Editor).Table!;
        Assert.Null(state.CellBackground);
        Assert.Equal(FormatState.Off, state.Border);
        message.Document.Selection.SelectAllChildren(message.Body.LastChild!);
        Assert.Null(new EditorState(message.Editor).Table);
        Assert.False(message.Editor.CanExecute(EditCommands.InsertRowBelow));
    }

    private static void Check(string rows, string expected, EditCommand command)
    {
        EditedMessage.Check($"<table><tbody>{rows}</tbody></table>", $"<table><tbody>{expected}</tbody></table>", command);
    }
}
