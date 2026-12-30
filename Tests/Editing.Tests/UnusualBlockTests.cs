using HyperText.Editing.Commands;
using Xunit;

namespace HyperText.Editing.Tests;

// Elements that messages use for something else than their usual purpose
public sealed class UnusualBlockTests
{
    // Many messages have a menu whose items are beside each other.
    [Theory]
    [InlineData("<ul><li>a</li><li>b[]c</li></ul>", "<ul><li>a</li><li>b</li><li style=\"display: block\">[]c</li></ul>")]
    [InlineData("<ul><li>a</li><li>b[]</li></ul>", "<ul><li>a</li><li>b</li><li style=\"display: block\">[]<br></li></ul>")]
    public void LineOfItemsCanEnd(string markup, string expected)
    {
        using var message = new EditedMessage(markup, "li { display: inline }");
        message.Check(expected, EditCommands.InsertParagraph);
    }

    // The heading decides about the look of the text.
    [Theory]
    [InlineData("<h4><div>a[]</div><p>b</p></h4>", "<h4><ol><li>a[]</li></ol><p>b</p></h4>")]
    [InlineData("<h4><div>a[]</div></h4>", "<h4><ol><li>a[]</li></ol></h4>")]
    public void HeadingAroundBlocksStays(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ToggleNumberedList);
    }
}
