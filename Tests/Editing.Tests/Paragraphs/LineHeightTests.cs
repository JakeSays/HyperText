using HyperText.Editing.Commands;
using HyperText.Editing.State;
using Xunit;

namespace HyperText.Editing.Tests.Paragraphs;

public sealed class LineHeightTests
{
    [Theory]
    [InlineData("<div>a[]</div>", "<div style=\"line-height: 1.5\">a[]</div>")]
    [InlineData("<div>a<br>b[]<br>c</div>", "<div>a<br><div style=\"line-height: 1.5\">b[]</div>c</div>")]
    [InlineData("<div style=\"line-height: 2\">a[]</div>", "<div style=\"line-height: 1.5\">a[]</div>")]
    [InlineData("<div style=\"font: 10px/2 Ahem\">a[]</div>", "<div style=\"font: 10px/2 Ahem; line-height: 1.5\">a[]</div>")]
    [InlineData("<div style=\"font-size: 10px; line-height: 15px\">a[]</div>", "<div style=\"font-size: 10px; line-height: 15px\">a[]</div>")]
    [InlineData("<ul><li>a[]</li></ul>", "<ul><li style=\"line-height: 1.5\">a[]</li></ul>")]
    // A larger height inside of the line would win.
    [InlineData("<div>a<span style=\"color: red; line-height: 3\">b[]</span></div>", "<div style=\"line-height: 1.5\">a<span style=\"color: red\">b[]</span></div>")]
    public void SetsHeight(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetLineHeight(1.5));
    }

    [Theory]
    [InlineData("<div style=\"line-height: 1.5\">a[]</div>", "<div>a[]</div>")]
    [InlineData("<div style=\"line-height: 1.5\"><p>a[]</p>b</div>", "<div style=\"line-height: 1.5\"><p style=\"line-height: normal\">a[]</p>b</div>")]
    public void FontDecidesAgain(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetLineHeight(null));
    }

    [Theory]
    [InlineData("<div>a[]</div>", null)]
    [InlineData("<div style=\"line-height: 1.5\">a[]</div>", 1.5)]
    [InlineData("<div style=\"line-height: 120%\">a[]</div>", 1.2)]
    [InlineData("<div style=\"font-size: 10px; line-height: 18px\">a[]</div>", 1.8)]
    [InlineData("<div style=\"line-height: 1.5\">[a</div><div style=\"line-height: 1.5\">b]</div>", 1.5)]
    [InlineData("<div style=\"line-height: 1.5\">[a</div><div>b]</div>", null)]
    public void StateContainsHeight(string markup, double? expected)
    {
        using var message = new EditedMessage(markup);
        Assert.Equal(expected, new EditorState(message.Editor).Paragraph.LineHeight);
    }
}
