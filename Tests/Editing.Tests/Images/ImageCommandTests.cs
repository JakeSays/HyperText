using HyperText.Editing.Commands;
using HyperText.Editing.State;
using Xunit;

namespace HyperText.Editing.Tests.Images;

public sealed class ImageCommandTests
{
    private const string Address = "cid:a";

    [Theory]
    [InlineData("<p>a[]b</p>", "<p>a<img src=\"cid:a\" alt=\"c\" width=\"100\" height=\"50\" style=\"width: 100px; height: 50px\">[]b</p>")]
    [InlineData("<p>[a]</p>", "<p><img src=\"cid:a\" alt=\"c\" width=\"100\" height=\"50\" style=\"width: 100px; height: 50px\">[]</p>")]
    public void InsertsPicture(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, new InsertImageCommand(Address, 100, 50, 300, "c"));
    }

    [Fact]
    public void LargePictureFitsIntoWindow()
    {
        EditedMessage.Check(
            "<p>[]<br></p>",
            "<p><img src=\"cid:a\" alt=\"\" width=\"300\" height=\"150\" style=\"width: 300px; height: 150px\">[]</p>",
            new InsertImageCommand(Address, 1000, 500, 300, null));
    }

    [Fact]
    public void ChangesSize()
    {
        EditedMessage.Check(
            "<p>a[<img src=\"b\" width=\"5\" style=\"color: red; height: 6px\">]c</p>",
            "<p>a[<img src=\"b\" width=\"20\" style=\"color: red; height: 10px; width: 20px\" height=\"10\">]c</p>",
            EditCommands.SetImageSize(20, 9.6));
        EditedMessage.Check(
            "<p>[<img src=\"b\" width=\"5\" height=\"6\" style=\"width: 5px; height: 6px\">]</p>",
            "<p>[<img src=\"b\" width=\"20\" style=\"width: 20px\">]</p>",
            EditCommands.SetImageSize(20, null));
        EditedMessage.Check(
            "<p>[<img src=\"b\" width=\"5\" height=\"6\" style=\"width: 5px; height: 6px\">]</p>",
            "<p>[<img src=\"b\">]</p>",
            EditCommands.SetImageSize(null, null));
    }

    [Fact]
    public void ChangesAlternativeText()
    {
        EditedMessage.Check("<p>[<img src=\"b\">]</p>", "<p>[<img src=\"b\" alt=\"c d\">]</p>", EditCommands.SetAlternativeText("c d"));
    }

    [Fact]
    public void StateDescribesPicture()
    {
        using var message = new EditedMessage("<p>a[<img src=\"b\" alt=\"c\" width=\"20\">]d</p>");
        var state = new EditorState(message.Editor).Image!;
        Assert.Equal("b", state.Address);
        Assert.Equal("c", state.AlternativeText);
        Assert.Equal(20, state.Width);
        Assert.Null(state.Height);
    }

    [Theory]
    [InlineData("<p>a[]<img src=\"b\"></p>")]
    [InlineData("<p>[a<img src=\"b\">]</p>")]
    [InlineData("<p>[a]</p>")]
    public void OtherSelectionIsNoPicture(string markup)
    {
        using var message = new EditedMessage(markup);
        Assert.Null(new EditorState(message.Editor).Image);
        Assert.False(message.Editor.CanExecute(EditCommands.SetAlternativeText("a")));
    }
}
