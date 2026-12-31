using System.Drawing;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using HyperText.Editing.State;
using Xunit;

namespace HyperText.Editing.Tests.Tables;

// The selected cells are a rectangle, as in word processors. The cells between them in the markup
// do not matter.
public sealed class CellRangeTests
{
    private const string Red = "<td style=\"background-color: #ff0000\">";

    [Theory]
    [InlineData(
        "<tr><td>a</td><td>[b</td><td>c</td></tr><tr><td>d</td><td>e]</td><td>f</td></tr>",
        "<tr><td>a</td>" + Red + "[b</td><td>c</td></tr><tr><td>d</td>" + Red + "e]</td><td>f</td></tr>")]
    // The selection goes to the left.
    [InlineData(
        "<tr><td>a</td><td>[b</td><td>c</td></tr><tr><td>d]</td><td>e</td><td>f</td></tr>",
        "<tr>" + Red + "a</td>" + Red + "[b</td><td>c</td></tr><tr>" + Red + "d]</td>" + Red + "e</td><td>f</td></tr>")]
    // The cell b also covers the next row, so this row belongs to the rectangle.
    [InlineData(
        "<tr><td>[a</td><td rowspan=\"2\">b]</td></tr><tr><td>c</td></tr><tr><td>d</td><td>e</td></tr>",
        "<tr>" + Red + "[a</td><td rowspan=\"2\" style=\"background-color: #ff0000\">b]</td></tr><tr>" + Red + "c</td></tr><tr><td>d</td><td>e</td></tr>")]
    public void IsRectangle(string rows, string expected)
    {
        Check(rows, expected, EditCommands.SetCellBackground(Color.Red));
    }

    // An end in an inner table belongs to the cell around this table.
    [Fact]
    public void IgnoresInnerTable()
    {
        const string Start = "<table><tbody><tr>";
        const string End = "</tr></tbody></table>";
        EditedMessage.Check(
            Start + "<td>" + Start + "<td>[a</td><td>b</td>" + End + "</td><td>c]</td><td>d</td>" + End,
            Start + Red + Start + "<td>[a</td><td>b</td>" + End + "</td>" + Red + "c]</td><td>d</td>" + End,
            EditCommands.SetCellBackground(Color.Red));
    }

    [Fact]
    public void FormatsWholeCells()
    {
        Check(
            "<tr><td>a[b</td><td>c</td></tr><tr><td>d]e</td><td>f</td></tr>",
            "<tr><td><b>[ab</b></td><td>c</td></tr><tr><td><b>de]</b></td><td>f</td></tr>",
            EditCommands.ToggleBold);
        Check(
            "<tr><td>a[b</td><td>c</td></tr><tr><td>d]e</td><td>f</td></tr>",
            "<tr><td><div style=\"text-align: center\">a[b</div></td><td>c</td></tr><tr><td><div style=\"text-align: center\">d]e</div></td><td>f</td></tr>",
            EditCommands.SetAlignment(ParagraphAlignment.Center));
    }

    [Fact]
    public void KeepsDirection()
    {
        using var message = new EditedMessage("<table><tbody><tr><td>[a</td><td>b]</td></tr></tbody></table>");
        var selection = message.Document.Selection;
        selection.SetBaseAndExtent(selection.Focus!.Value.Node, 1, selection.Anchor!.Value.Node, 0);
        message.Editor.Execute(EditCommands.ToggleBold);
        Assert.True(message.Editor.Session.IsBackward);
        Assert.Equal("<table><tbody><tr><td><b>[a</b></td><td><b>b]</b></td></tr></tbody></table>", message.GetMarkup());
    }

    [Fact]
    public void ClearsCells()
    {
        const string Rows = "<tr><td>a[b</td><td>c</td></tr><tr><td>d]e</td><td>f</td></tr>";
        Check(Rows, "<tr><td>[]<br></td><td>c</td></tr><tr><td><br></td><td>f</td></tr>", EditCommands.DeleteBackward);
        Check(Rows, "<tr><td>x[]</td><td>c</td></tr><tr><td><br></td><td>f</td></tr>", EditCommands.InsertText("x"));
        Check(
            "<tr><td><b>a[b</b></td><td>c]</td></tr>",
            "<tr><td><b>x[]</b></td><td><br></td></tr>",
            EditCommands.InsertText("x"));
    }

    [Fact]
    public void DeletesSelectedColumn()
    {
        Check(
            "<tr><td>[a</td><td>b</td></tr><tr><td>c]</td><td>d</td></tr>",
            "<tr><td>[]b</td></tr><tr><td>d</td></tr>",
            EditCommands.DeleteColumns);
    }

    [Fact]
    public void ReportsStateOfSelectedCells()
    {
        using var message = new EditedMessage(
            "<table><tbody><tr><td><b>[a</b></td><td>b</td></tr><tr><td><b>c]</b></td><td>d</td></tr></tbody></table>");
        Assert.Equal(FormatState.On, new EditorState(message.Editor).Text.Bold);
    }

    private static void Check(string rows, string expected, EditCommand command)
    {
        const string Start = "<table><tbody>";
        const string End = "</tbody></table>";
        EditedMessage.Check(Start + rows + End, Start + expected + End, command);
    }
}
