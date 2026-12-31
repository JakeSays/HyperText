using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Email;
using HyperText.Editing.Formats;
using HyperText.Editing.State;
using Xunit;

namespace HyperText.Editing.Tests;

// Text from an input method that the user has not confirmed yet, for example while writing Japanese
public sealed class CompositionTests
{
    [Theory]
    [InlineData("<div>a[]b</div>", "<div>axy[]b</div>")]
    [InlineData("<div>a[b]c</div>", "<div>axy[]c</div>")]
    [InlineData("<div>[]<br></div>", "<div>xy[]</div>")]
    [InlineData("<div><b>a[]</b></div>", "<div><b>axy[]</b></div>")]
    [InlineData("<div><a href=\"z\">a[]</a></div>", "<div><a href=\"z\">a</a>xy[]</div>")]
    [InlineData("<div>a[b</div><p>c]d</p>", "<div>axy[]d</div>")]
    public void DisplaysText(string markup, string expected)
    {
        using var message = new EditedMessage(markup);
        var before = message.GetMarkup();
        message.Editor.SetComposition("x");
        message.Editor.SetComposition("xy");
        Assert.Equal(expected, message.GetMarkup());
        Assert.True(message.Editor.HasComposition);
        Assert.False(message.Editor.History.CanUndo);
        Assert.False(message.Editor.History.IsModified);

        // The user can also cancel the input. A selected text comes back then.
        message.Editor.SetComposition("");
        Assert.Equal(before, message.GetMarkup());
        Assert.False(message.Editor.HasComposition);
    }

    [Fact]
    public void ConfirmedTextIsOneStep()
    {
        using var message = new EditedMessage("<div>a[b]c</div>");
        message.Editor.SetComposition("x");
        message.Editor.SetComposition("y");
        message.Editor.SetComposition("");
        message.Editor.Type("z");
        Assert.Equal("<div>az[]c</div>", message.GetMarkup());
        message.Editor.History.Undo();
        Assert.Equal("<div>a[b]c</div>", message.GetMarkup());
        Assert.False(message.Editor.History.CanUndo);
    }

    // The input method needs the place of the text for its window.
    [Fact]
    public void KnowsStart()
    {
        using var message = new EditedMessage("<div>a[]b</div>");
        Assert.Null(message.Editor.CompositionStart);
        message.Editor.SetComposition("xy");
        var start = message.Editor.CompositionStart;
        Assert.Equal(1, start?.Offset);
        Assert.Equal(message.Editor.Session.Start.Node, start?.Node);
        message.Editor.RemoveComposition();
        Assert.Null(message.Editor.CompositionStart);
    }

    [Fact]
    public void CommandRemovesText()
    {
        using var message = new EditedMessage("<div>a[]b</div>");
        message.Editor.SetComposition("x");
        message.Editor.Execute(EditCommands.InsertParagraph);
        Assert.Equal("<div>a</div><div>[]b</div>", message.GetMarkup());
        Assert.False(message.Editor.HasComposition);
    }

    // The host can save a draft while the user writes. The text is not a part of it, but stays
    // visible.
    [Fact]
    public void FinishedMessageLacksText()
    {
        using var message = new EditedMessage("<div>a[]b</div>");
        message.Editor.SetComposition("x");
        var result = OutgoingMessage.Create(message.Editor, [], []);
        Assert.Contains("ab", result.Html);
        Assert.DoesNotContain("axb", result.Html);
        Assert.Equal("<div>ax[]b</div>", message.GetMarkup());
        Assert.True(message.Editor.HasComposition);
    }

    // The user has chosen the format before.
    [Fact]
    public void TextHasChosenFormat()
    {
        using var message = new EditedMessage("<div>a[]</div>");
        message.Editor.Execute(EditCommands.ToggleBold);
        message.Editor.SetComposition("x");
        Assert.Equal("<div>a<b>x[]</b></div>", message.GetMarkup());
        message.Editor.SetComposition("");
        Assert.Equal(FormatState.On, new EditorState(message.Editor).Text.Bold);
        message.Editor.Type("y");
        Assert.Equal("<div>a<b>y[]</b></div>", message.GetMarkup());
    }

    [Fact]
    public void NeedsPlace()
    {
        using var message = new EditedMessage("<div>a[]b</div>");
        message.Document.Selection.RemoveAllRanges();
        message.Editor.SetComposition("x");
        Assert.False(message.Editor.HasComposition);
        Assert.Equal("ab", message.Body.TextContent);
        Assert.Equal(new DomPosition(message.Body, 0), message.Editor.Session.Start);
    }
}
