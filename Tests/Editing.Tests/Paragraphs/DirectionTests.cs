using HyperText.Editing.Commands;
using HyperText.Editing.Paragraphs;
using HyperText.Editing.State;
using Xunit;

namespace HyperText.Editing.Tests.Paragraphs;

public sealed class DirectionTests
{
    [Theory]
    [InlineData("<div>a[]</div>", "<div dir=\"rtl\">a[]</div>")]
    [InlineData("<div>[a</div><div>b]</div>", "<div dir=\"rtl\">[a</div><div dir=\"rtl\">b]</div>")]
    [InlineData("<div>a<br>b[]</div>", "<div>a<br><div dir=\"rtl\">b[]</div></div>")]
    [InlineData("<div style=\"direction: ltr\">a[]</div>", "<div dir=\"rtl\">a[]</div>")]
    // The indent changes its side.
    [InlineData("<div style=\"margin-left: 40px\">a[]</div>", "<div dir=\"rtl\" style=\"margin-right: 40px\">a[]</div>")]
    // A list has its bullets on one side.
    [InlineData("<ul><li>a[]</li><li>b</li></ul>", "<ul dir=\"rtl\"><li>a[]</li><li>b</li></ul>")]
    [InlineData("<ul><li>a<ol dir=\"ltr\"><li>b[]</li></ol></li></ul>", "<ul dir=\"rtl\"><li>a<ol><li>b[]</li></ol></li></ul>")]
    [InlineData(
        "<ul><li><table><tbody><tr><td>a[]</td></tr></tbody></table></li></ul>",
        "<ul><li><table><tbody><tr><td><div dir=\"rtl\">a[]</div></td></tr></tbody></table></li></ul>")]
    public void TextStartsOnTheRight(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetDirection(WritingDirection.RightToLeft));
    }

    [Theory]
    [InlineData("<div dir=\"rtl\">a[]</div>", "<div>a[]</div>")]
    [InlineData("<div dir=\"rtl\"><p>a[]</p>b</div>", "<div dir=\"rtl\"><p dir=\"ltr\">a[]</p>b</div>")]
    [InlineData("<div dir=\"rtl\" style=\"margin-right: 40px\">a[]</div>", "<div style=\"margin-left: 40px\">a[]</div>")]
    public void TextStartsOnTheLeft(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetDirection(WritingDirection.LeftToRight));
    }

    [Fact]
    public void NextParagraphHasSameDirection()
    {
        EditedMessage.Check(
            "<div>a[]</div>",
            "<div dir=\"rtl\">a</div><div dir=\"rtl\">b[]</div>",
            EditCommands.SetDirection(WritingDirection.RightToLeft),
            EditCommands.InsertParagraph,
            EditCommands.InsertText("b"));
    }

    [Theory]
    [InlineData("<div>a[]</div>", WritingDirection.LeftToRight)]
    [InlineData("<div dir=\"rtl\">a[]</div>", WritingDirection.RightToLeft)]
    [InlineData("<div dir=\"rtl\">[a</div><div>b]</div>", null)]
    public void StateContainsDirection(string markup, WritingDirection? expected)
    {
        using var message = new EditedMessage(markup);
        Assert.Equal(expected, new EditorState(message.Editor).Paragraph.Direction);
    }
}
