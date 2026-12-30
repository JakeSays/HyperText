using System;
using System.Drawing;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.History;
using HyperText.Editing.Output;
using HyperText.Editing.Paragraphs;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.Output;

public sealed class PlainTextModeTests
{
    private const string Start = "<div style=\"white-space: pre-wrap\">";
    private const string Quote = "<blockquote type=\"cite\" style=\"margin: 0 0 0 8px; border-left: 1px solid #cccccc; padding-left: 8px\">";

    [Theory]
    [InlineData("<h1>a</h1><p><b>b</b> <a href=\"https://c.example/\">d</a></p>", Start + "<div>a</div><div><br></div><div>b d &lt;https://c.example/&gt;</div></div>")]
    [InlineData("<ol><li>a<ul><li>b</ul></ol>", Start + "<div>1. a</div><div>   - b</div></div>")]
    [InlineData("<table><tr><td>a<td>b</table>", Start + "<div>a\tb</div></div>")]
    [InlineData("<div>a &nbsp; b</div><div><br></div><div><br></div>", Start + "<div>a   b</div><div><br></div><div><br></div></div>")]
    [InlineData("<div>a</div><img src=\"b\" alt=\"c\">", Start + "<div>a</div><div>[c]</div></div>")]
    // Signs for quotes and quote elements have the same result.
    [InlineData("a<blockquote style=\"margin: 0\">b<blockquote style=\"margin: 0\">c</blockquote>d</blockquote>", Start + "<div>a</div>" + Quote + "<div>b</div>" + Quote + "<div>c</div></blockquote><div>d</div></blockquote></div>")]
    [InlineData("<div>&gt; a</div><div>&gt;&gt; b</div><div>&gt; &gt; c</div><div>&gt;</div>", Start + Quote + "<div>a</div>" + Quote + "<div>b</div><div>c</div></blockquote><div><br></div></blockquote></div>")]
    // The parts remain.
    [InlineData(
        "<div>a</div><div class=\"htmlcontrol-signature\"><i>b</i></div><div class=\"htmlcontrol-quote\"><u>c</u></div>",
        Start + "<div>a</div></div><div class=\"htmlcontrol-signature\">" + Start + "<div>b</div></div></div><div class=\"htmlcontrol-quote\">" + Start + "<div>c</div></div></div>")]
    public void OnlyLinesAndQuotesRemain(string markup, string expected)
    {
        using var message = Convert(markup);
        Assert.Equal(expected, message.Body.InnerHtml);
        message.CheckTree();
    }

    [Fact]
    public void QuoteLevelsAreLimited()
    {
        using var message = new EditedMessage("<div>&gt;&gt;&gt; a[]</div>");
        message.Options.MaximumQuoteLevel = 2;
        message.Editor.Execute(new ConvertToPlainTextCommand(EditStepKind.Command));
        Assert.Equal(Start + Quote + Quote + "<div>&gt; a</div></blockquote></blockquote></div>", message.Body.InnerHtml);
    }

    [Fact]
    public void LinesHaveTheFontOfNewText()
    {
        using var message = new EditedMessage("<h1>a[]</h1>");
        new TextFormat("monospace", 10).AddTo(message.Options.DefaultFormats);
        message.Editor.Execute(new ConvertToPlainTextCommand(EditStepKind.Command));
        Assert.Equal("<div style=\"font-family: monospace; font-size: 10pt; white-space: pre-wrap\"><div>a</div></div>", message.Body.InnerHtml);
    }

    // The user can return to the formatted message.
    [Fact]
    public void ConversionIsOneStep()
    {
        EditedMessage.Check("<p>a</p><p>b[]</p>", Start + "<div>a</div><div><br></div><div>b[]</div></div>", new ConvertToPlainTextCommand(EditStepKind.Command));
        EditedMessage.Check("[]", Start + "<div>[]<br></div></div>", new ConvertToPlainTextCommand(EditStepKind.Command));
    }

    [Theory]
    [InlineData("<p>ab</p><p>c <b>d[]e</b> f</p>", "<div>c d[]e f</div>")]
    [InlineData("<ol><li>a</li><li>b[]c</li></ol>", "<div>2. b[]c</div>")]
    [InlineData("<div>a</div><div>[]<br></div><div>b</div>", "<div>[]<br></div>")]
    [InlineData("<blockquote>a[]b</blockquote>", "<div>a[]b</div>")]
    [InlineData("<div>a</div><div class=\"htmlcontrol-signature\">b[]</div>", "<div>b[]</div>")]
    [InlineData("<div>a[bc]d</div>", "<div>a[]bcd</div>")]
    [InlineData("<div>a<br>b[]c<br>d</div>", "<div>b[]c</div>")]
    public void CaretStays(string markup, string expected)
    {
        using var message = new EditedMessage(markup);
        message.Editor.Execute(new ConvertToPlainTextCommand(EditStepKind.Command));
        Assert.Contains(expected, message.GetMarkup());
    }

    // Both the text and a second conversion are the same as before.
    [Fact]
    public void RandomConversionsKeepText()
    {
        const int Count = 1500;
        for (var seed = 0; seed < Count; seed++)
        {
            using var message = new EditedMessage(new RandomMarkup(new Random(seed)).Create() + "<p>[]x</p>");
            var expected = new PlainTextWriter(message.Editor.Session).Write();
            message.Editor.Execute(new ConvertToPlainTextCommand(EditStepKind.Command));
            var actual = new PlainTextWriter(message.Editor.Session).Write();
            Assert.True(expected == actual, $"Seed {seed}\n{expected}\n---\n{actual}");
            message.CheckTree();
            var markup = message.Body.InnerHtml;
            message.Editor.Execute(new ConvertToPlainTextCommand(EditStepKind.Command));
            Assert.Equal(markup, message.Body.InnerHtml);
        }
    }

    [Fact]
    public void FormatsAreNotAvailable()
    {
        using var message = new EditedMessage("<div>a[b]</div>");
        message.Options.AllowFormatting = false;
        foreach (var command in (ReadOnlySpan<EditCommand>)
            [
                EditCommands.ToggleBold,
                EditCommands.SetTextColor(Color.Red),
                EditCommands.ToggleBulletedList,
                EditCommands.SetAlignment(ParagraphAlignment.Center),
                EditCommands.SetParagraphStyle(ParagraphStyle.Heading1),
                EditCommands.SetLink("https://a.example/"),
                EditCommands.InsertTable(2, 2),
                EditCommands.InsertHorizontalLine,
            ])
        {
            Assert.False(message.Editor.CanExecute(command));
        }

        message.Check("<div>ac</div><blockquote " + Quote["<blockquote ".Length..] + "<div>[]<br></div></blockquote>", EditCommands.InsertText("c"), EditCommands.InsertParagraph, EditCommands.ToggleQuote);
    }

    private static EditedMessage Convert(string markup)
    {
        var message = new EditedMessage(markup + "[]");
        message.Editor.Execute(new ConvertToPlainTextCommand(EditStepKind.Command));
        return message;
    }
}
