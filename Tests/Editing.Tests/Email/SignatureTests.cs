using HyperText.Editing.Commands;
using HyperText.Editing.Email;
using HyperText.Editing.Formats;
using HyperText.Editing.Output;
using Xunit;

namespace HyperText.Editing.Tests.Email;

public sealed class SignatureTests
{
    private const string Start = "<div class=\"htmlcontrol-signature\">";
    private const string Quote = "<div class=\"htmlcontrol-quote\"><blockquote type=\"cite\">q</blockquote></div>";
    private const string Line = "<div><br></div>";

    [Theory]
    // The text and the signature have an empty line between them, and so do the signature and the
    // original.
    [InlineData("<div>a[]</div>", "<b>s</b>", "<div>a[]</div>" + Line + Start + "<b>s</b></div>")]
    [InlineData("<div>a[]</div>" + Line, "s", "<div>a[]</div>" + Line + Start + "s</div>")]
    [InlineData("<div>[]<br></div>", "s", "<div>[]<br></div>" + Line + Start + "s</div>")]
    [InlineData("<div>[]<br></div>" + Line + Quote, "s", "<div>[]<br></div>" + Line + Start + "s</div>" + Line + Quote)]
    // The place for the text is missing.
    [InlineData("[]" + Quote, "s", "<div>[]<br></div>" + Line + Start + "s</div>" + Line + Quote)]
    // An existing one is exchanged, and a caret in it stays there.
    [InlineData("<div>a[]</div>" + Start + "s</div>" + Quote, "t", "<div>a[]</div>" + Start + "t</div>" + Quote)]
    [InlineData("<div>a</div>" + Start + "s[]</div>", "<p>t</p>", "<div>a</div>" + Start + "<p>[]t</p></div>")]
    // An empty one goes away together with an empty line.
    [InlineData("<div>a[]</div>" + Line + Start + "s</div>", "", "<div>a[]</div>")]
    [InlineData("<div>[]<br></div>" + Line + Start + "s</div>" + Line + Quote, "", "<div>[]<br></div>" + Line + Quote)]
    [InlineData("<div>a[]</div>" + Start + "s</div>" + Quote, "", "<div>a[]</div>" + Quote)]
    // The reader would not see this one.
    [InlineData("<div>a[]</div>", "<p></p>", "<div>a[]</div>")]
    public void SignatureIsBetweenTextAndOriginal(string markup, string signature, string expected)
    {
        EditedMessage.Check(markup, expected, new SetSignatureCommand(signature));
    }

    [Fact]
    public void EmptyMessageGetsLines()
    {
        using var message = new EditedMessage("[]");
        new TextFormat("Arial", null).AddTo(message.Options.DefaultFormats);
        message.Editor.Execute(new SetSignatureCommand("s"));
        const string Style = "style=\"font-family: Arial\"";
        Assert.Equal(
            $"<div {Style}>[]<br></div><div {Style}><br></div><div class=\"htmlcontrol-signature\" {Style}>s</div>",
            message.GetMarkup());
    }

    // The host adds the signature before the user starts to type, so it is not a change by the
    // user.
    [Fact]
    public void SignatureIsPartOfTheOriginalState()
    {
        using var message = new EditedMessage("<div>a[]</div>");
        message.Editor.Execute(new SetSignatureCommand("s"));
        Assert.False(message.Editor.History.CanUndo);
        Assert.False(message.Editor.History.IsModified);
        message.Editor.Type("b");
        message.Editor.Execute(new SetSignatureCommand("t"));
        Assert.Contains("t</div>", message.GetMarkup());
        message.Editor.Execute(EditCommands.Undo);
        Assert.Equal("<div>ab[]</div>" + Line + Start + "s</div>", message.GetMarkup());
        message.Editor.Execute(EditCommands.Undo);
        Assert.Equal("<div>a[]</div>" + Line + Start + "s</div>", message.GetMarkup());
        Assert.False(message.Editor.History.CanUndo);
    }

    [Fact]
    public void NothingToRemove()
    {
        using var message = new EditedMessage("<div>a[]</div>");
        Assert.False(message.Editor.CanExecute(new SetSignatureCommand("")));
    }

    // Mail programs recognize this line, and leave out the signature in a reply.
    [Theory]
    [InlineData("<div>a[]</div>" + Line + Start + "<div>s</div><div>t</div></div>", "a\n\n-- \ns\nt\n")]
    [InlineData("<div>a[]</div>" + Start + "<div>--</div><div>s</div></div>", "a\n--\ns\n")]
    [InlineData("<div>a[]</div>" + Line + Start + "s</div>" + Line + Quote, "a\n\n-- \ns\n\n> q\n")]
    public void PlainTextHasSeparator(string markup, string expected)
    {
        using var message = new EditedMessage(markup, "blockquote { margin: 0 }");
        Assert.Equal(expected, new PlainTextWriter(message.Editor.Session).Write());
    }
}
