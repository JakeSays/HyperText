using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Editing.Tests.Tables;

public sealed class SplitCellsTests
{
    [Theory]
    [InlineData(
        "<tr><td colspan=\"2\">a[]</td></tr><tr><td>b</td><td>c</td></tr>",
        "<tr><td>a[]</td><td><br></td></tr><tr><td>b</td><td>c</td></tr>")]
    [InlineData(
        "<tr><td colspan=\"2\" rowspan=\"2\">a[]</td><td>x</td></tr><tr><td>y</td></tr><tr><td>1</td><td>2</td><td>3</td></tr>",
        "<tr><td>a[]</td><td><br></td><td>x</td></tr><tr><td><br></td><td><br></td><td>y</td></tr><tr><td>1</td><td>2</td><td>3</td></tr>")]
    // The rest of the rows of this part of the table
    [InlineData(
        "<tr><td>x</td><td rowspan=\"0\">a[]</td></tr><tr><td>y</td></tr>",
        "<tr><td>x</td><td>a[]</td></tr><tr><td>y</td><td><br></td></tr>")]
    [InlineData(
        "<tr><td colspan=\"2\" style=\"width: 60%\">a[]</td><td>x</td></tr>",
        "<tr><td style=\"width: 30%\">a[]</td><td style=\"width: 30%\"><br></td><td>x</td></tr>")]
    public void UnmergesCells(string rows, string expected)
    {
        Check(rows, expected, EditCommands.UnmergeCells);
    }

    [Theory]
    [InlineData(
        "<tr><td>a[]</td><td>b</td></tr><tr><td>c</td><td>d</td></tr>",
        "<tr><td>a[]</td><td><br></td><td>b</td></tr><tr><td colspan=\"2\">c</td><td>d</td></tr>")]
    // A merged cell already covers enough columns.
    [InlineData(
        "<tr><td colspan=\"3\">a[]</td></tr><tr><td>b</td><td>c</td><td>d</td></tr>",
        "<tr><td colspan=\"2\">a[]</td><td><br></td></tr><tr><td>b</td><td>c</td><td>d</td></tr>")]
    [InlineData(
        "<tr><td style=\"width: 40%\">a[]</td><td style=\"width: 60%\">b</td></tr><tr><td style=\"width: 40%\">c</td><td style=\"width: 60%\">d</td></tr>",
        "<tr><td style=\"width: 20%\">a[]</td><td style=\"width: 20%\"><br></td><td style=\"width: 60%\">b</td></tr>"
        + "<tr><td style=\"width: 40%\" colspan=\"2\">c</td><td style=\"width: 60%\">d</td></tr>")]
    // Both parts have a padding and only half of the rest.
    [InlineData(
        "<tr><td style=\"width: 90px; padding: 0 5px\">a[]</td></tr>",
        "<tr><td style=\"width: 40px; padding: 0 5px\">a[]</td><td style=\"width: 40px; padding: 0 5px\"><br></td></tr>")]
    public void SplitsIntoColumns(string rows, string expected)
    {
        Check(rows, expected, EditCommands.SplitCells(1, 2));
    }

    [Theory]
    [InlineData(
        "<tr><td>a[]</td><td>b</td></tr><tr><td>c</td><td>d</td></tr>",
        "<tr><td>a[]</td><td rowspan=\"2\">b</td></tr><tr><td><br></td></tr><tr><td>c</td><td>d</td></tr>")]
    [InlineData(
        "<tr><td>a</td><td>b[]</td><td>c</td></tr>",
        "<tr><td rowspan=\"2\">a</td><td>b[]</td><td rowspan=\"2\">c</td></tr><tr><td><br></td></tr>")]
    [InlineData(
        "<tr><td>a</td><td rowspan=\"2\">b[]</td><td>c</td></tr><tr><td>d</td><td>e</td></tr>",
        "<tr><td>a</td><td>b[]</td><td>c</td></tr><tr><td>d</td><td><br></td><td>e</td></tr>")]
    [InlineData(
        "<tr style=\"height: 40px\"><td>a[]</td></tr>",
        "<tr style=\"height: 40px\"><td>a[]</td></tr><tr><td><br></td></tr>")]
    public void SplitsIntoRows(string rows, string expected)
    {
        Check(rows, expected, EditCommands.SplitCells(2, 1));
    }

    [Fact]
    public void SplitsSeveralCells()
    {
        Check(
            "<tr><td>[a</td><td>b]</td></tr>",
            "<tr><td>[a</td><td><br></td><td>b]</td><td><br></td></tr>",
            EditCommands.SplitCells(1, 2));
    }

    [Theory]
    [InlineData("<col><col width=\"20\">", "<col><col width=\"10\"><col width=\"10\">")]
    [InlineData("<col span=\"2\" width=\"20\">", "<col width=\"20\"><col width=\"10\"><col width=\"10\">")]
    public void SplitsColumnElements(string columns, string expected)
    {
        EditedMessage.Check(
            $"<table><colgroup>{columns}</colgroup><tbody><tr><td>a</td><td>b[]</td></tr></tbody></table>",
            $"<table><colgroup>{expected}</colgroup><tbody><tr><td>a</td><td>b[]</td><td><br></td></tr></tbody></table>",
            EditCommands.SplitCells(1, 2));
    }

    [Theory]
    [InlineData("<table><tbody><tr><td>a[]</td></tr></tbody></table>", false, true)]
    [InlineData("<table><tbody><tr><td rowspan=\"2\">a[]</td><td>b</td></tr><tr><td>c</td></tr></tbody></table>", true, true)]
    [InlineData("<p>a[]</p>", false, false)]
    public void IsOnlyPossibleInTable(string markup, bool canUnmerge, bool canSplit)
    {
        using var message = new EditedMessage(markup);
        Assert.Equal(canUnmerge, EditCommands.UnmergeCells.CanExecute(message.Editor));
        Assert.Equal(canSplit, EditCommands.SplitCells(2, 1).CanExecute(message.Editor));
    }

    private static void Check(string rows, string expected, EditCommand command)
    {
        const string Start = "<table><tbody>";
        const string End = "</tbody></table>";
        EditedMessage.Check(Start + rows + End, Start + expected + End, command);
    }
}
