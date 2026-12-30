using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Editing.Tests.Tables;

public sealed class MergeCellsTests
{
    private const string Start = "<table><tbody>";
    private const string End = "</tbody></table>";

    [Theory]
    [InlineData(
        "<tr><td>[a</td><td>b]</td><td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>",
        "<tr><td colspan=\"2\">a<div>b[]</div></td><td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>")]
    [InlineData(
        "<tr><td>[a</td><td>b</td></tr><tr><td>c]</td><td>d</td></tr>",
        "<tr><td rowspan=\"2\">a<div>c[]</div></td><td>b</td></tr><tr><td>d</td></tr>")]
    [InlineData(
        "<tr><td>[a</td><td>b</td><td>x</td></tr><tr><td>c</td><td>d]</td><td>y</td></tr><tr><td>1</td><td>2</td><td>3</td></tr>",
        "<tr><td colspan=\"2\" rowspan=\"2\">a<div>b</div><div>c</div><div>d[]</div></td><td>x</td></tr><tr><td>y</td></tr><tr><td>1</td><td>2</td><td>3</td></tr>")]
    // Merged cells can be a part of the new one.
    [InlineData(
        "<tr><td colspan=\"2\">[a</td><td>x</td></tr><tr><td>c</td><td>d]</td><td>y</td></tr><tr><td>1</td><td>2</td><td>3</td></tr>",
        "<tr><td colspan=\"2\" rowspan=\"2\">a<div>c</div><div>d[]</div></td><td>x</td></tr><tr><td>y</td></tr><tr><td>1</td><td>2</td><td>3</td></tr>")]
    public void MergesCells(string rows, string expected)
    {
        Check(rows, expected);
    }

    // The table does not keep rows or columns that only consist of merged cells.
    [Theory]
    [InlineData("<tr><td>[a</td><td>b]</td></tr>", "<tr><td>a<div>b[]</div></td></tr>")]
    [InlineData("<tr><td>[a</td></tr><tr><td>b]</td></tr>", "<tr><td>a<div>b[]</div></td></tr>")]
    [InlineData(
        "<tr><td colspan=\"2\">a</td><td>b</td></tr><tr><td>[c</td><td>d]</td><td>e</td></tr>",
        "<tr><td>a</td><td>b</td></tr><tr><td>c<div>d[]</div></td><td>e</td></tr>")]
    [InlineData(
        "<tr><td rowspan=\"2\">a</td><td>[b</td></tr><tr><td>c]</td></tr><tr><td>d</td><td>e</td></tr>",
        "<tr><td>a</td><td>b<div>c[]</div></td></tr><tr><td>d</td><td>e</td></tr>")]
    public void RemovesUselessRowsAndColumns(string rows, string expected)
    {
        Check(rows, expected);
    }

    [Theory]
    [InlineData("<tr><td>[<br></td><td><br>]</td><td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>", "<td colspan=\"2\">[]<br></td>")]
    [InlineData("<tr><td>[<br></td><td>b]</td><td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>", "<td colspan=\"2\">b[]</td>")]
    [InlineData("<tr><td>[a</td><td><br>]</td><td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>", "<td colspan=\"2\">a[]</td>")]
    [InlineData("<tr><td>[a</td><td><p>b</p>1<br>2<ul><li>3]</li></ul></td><td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>", "<td colspan=\"2\">a<p>b</p><div>1<br>2</div><ul><li>3[]</li></ul></td>")]
    // The text keeps the look that its cell gave to it.
    [InlineData("<tr><td>[a</td><th>b]</th><td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>", "<td colspan=\"2\">a<div style=\"font-weight: bold; text-align: center\">b[]</div></td>")]
    [InlineData("<tr><td>[<br></td><td style=\"color: red\">b]</td><td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>", "<td colspan=\"2\"><div style=\"color: rgb(255, 0, 0)\">b[]</div></td>")]
    [InlineData("<tr><td>[a</td><td dir=\"rtl\">b]</td><td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>", "<td colspan=\"2\">a<div dir=\"rtl\">b[]</div></td>")]
    public void MovesContent(string rows, string expected)
    {
        Check(rows, "<tr>" + expected + "<td>c</td></tr><tr><td>d</td><td>e</td><td>f</td></tr>");
    }

    [Theory]
    [InlineData("style=\"width: 20%\"", "style=\"width: 30%\"", "colspan=\"2\" style=\"width: 50%\"")]
    [InlineData("width=\"20\"", "width=\"30\"", "colspan=\"2\" width=\"52\"")]
    [InlineData("style=\"width: 20px; padding: 0 5px\"", "style=\"width: 30px; padding: 0 5px\"", "colspan=\"2\" style=\"width: 60px; padding: 0 5px\"")]
    [InlineData("style=\"width: 20px\"", "style=\"width: 30%\"", "colspan=\"2\"")]
    [InlineData("style=\"width: 20px\"", "", "colspan=\"2\"")]
    public void AddsWidths(string first, string second, string expected)
    {
        const string Rest = "<tr><td>c</td><td>d</td></tr>";
        using var message = new EditedMessage($"{Start}<tr><td {first}>[a</td><td {second}>b]</td></tr>{Rest}{End}");
        message.Editor.Execute(EditCommands.MergeCells);
        var cell = message.Body.FirstElementChild!.FirstElementChild!.FirstElementChild!.FirstElementChild!;
        using var expectedMessage = new EditedMessage($"{Start}<tr><td {expected}>[]</td></tr>{End}");
        var expectedCell = expectedMessage.Body.FirstElementChild!.FirstElementChild!.FirstElementChild!.FirstElementChild!;
        Assert.Equal(expectedCell.Attributes.Entries.Length, cell.Attributes.Entries.Length);
        foreach (var attribute in expectedCell.Attributes.Entries)
        {
            Assert.Equal(attribute.Value, cell.GetAttribute(attribute.Name));
        }
    }

    [Fact]
    public void MergesColumnElements()
    {
        EditedMessage.Check(
            "<table><colgroup><col width=\"10\"><col span=\"2\" width=\"20\"></colgroup><tbody><tr><td>[a</td><td>b]</td><td>c</td></tr></tbody></table>",
            "<table><colgroup><col width=\"30\"><col width=\"20\"></colgroup><tbody><tr><td>a<div>b[]</div></td><td>c</td></tr></tbody></table>",
            EditCommands.MergeCells);
    }

    // A cell cannot continue in another part of the table.
    [Theory]
    [InlineData("<table><thead><tr><th>[a</th></tr></thead><tbody><tr><td>b]</td></tr></tbody></table>", false)]
    [InlineData("<table><tbody><tr><td>a[]</td><td>b</td></tr></tbody></table>", false)]
    [InlineData("<table><tbody><tr><td>[a]</td><td>b</td></tr></tbody></table>", false)]
    [InlineData("<p>[a</p><table><tbody><tr><td>b]</td></tr></tbody></table>", false)]
    [InlineData("<table><tbody><tr><td>[a</td><td>b]</td></tr></tbody></table>", true)]
    public void IsOnlyPossibleForSeveralCells(string markup, bool expected)
    {
        using var message = new EditedMessage(markup);
        Assert.Equal(expected, EditCommands.MergeCells.CanExecute(message.Editor));
    }

    private static void Check(string rows, string expected)
    {
        EditedMessage.Check(Start + rows + End, Start + expected + End, EditCommands.MergeCells);
    }
}
