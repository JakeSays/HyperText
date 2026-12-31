using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using Xunit;

namespace HyperText.Editing.Tests;

public sealed class ParagraphFormatTests
{
    private const string Quote = "<blockquote type=\"cite\" style=\"margin: 0 0 0 8px; border-left: 1px solid #cccccc; padding-left: 8px\">";

    [Theory]
    [InlineData("<div>a[]</div>", "<div style=\"text-align: center\">a[]</div>")]
    [InlineData("<div>[a</div><div>b</div><div>]c</div>", "<div style=\"text-align: center\">[a</div><div style=\"text-align: center\">b</div><div>]c</div>")]
    [InlineData("<div>a<br>b[]<br>c</div>", "<div>a<br><div style=\"text-align: center\">b[]</div>c</div>")]
    [InlineData("<p>a<br>b[]<br>c</p>", "<p>a</p><p style=\"text-align: center\">b[]</p><p>c</p>")]
    [InlineData("<div align=\"right\">a[]</div>", "<div style=\"text-align: center\">a[]</div>")]
    [InlineData("<center>a[]</center>", "<center>a[]</center>")]
    [InlineData("<ul><li>a[]</li></ul>", "<ul><li style=\"text-align: center\">a[]</li></ul>")]
    [InlineData("<table><tbody><tr><td>a[]</td></tr></tbody></table>", "<table><tbody><tr><td><div style=\"text-align: center\">a[]</div></td></tr></tbody></table>")]
    public void Centers(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetAlignment(ParagraphAlignment.Center));
    }

    [Theory]
    [InlineData("<div style=\"text-align: center\">a[]</div>", "<div>a[]</div>")]
    [InlineData("<center>a[]</center>", "<center style=\"text-align: left\">a[]</center>")]
    [InlineData("<center>a[]<div>b</div></center>", "<center><div style=\"text-align: left\">a[]</div><div>b</div></center>")]
    public void AlignsLeft(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetAlignment(ParagraphAlignment.Left));
    }

    [Theory]
    [InlineData("<div>a[]</div>", "<h2>a[]</h2>")]
    [InlineData("<div style=\"font-family: Ahem; font-size: 11pt\">a[]</div>", "<h2 style=\"font-family: Ahem\">a[]</h2>")]
    [InlineData("<h1>a[]</h1>", "<h2>a[]</h2>")]
    [InlineData("a<br>b[]", "a<br><h2>b[]</h2>")]
    [InlineData("<ul><li>a[]</li></ul>", "<ul><li><h2>a[]</h2></li></ul>")]
    [InlineData("<pre>a\n  b[]\nc</pre>", "<pre>a</pre><h2>&nbsp; b[]</h2><pre>c</pre>")]
    public void CreatesHeading(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetParagraphStyle(ParagraphStyle.Heading2));
    }

    [Theory]
    [InlineData("<h1>a[]</h1>", "<div>a[]</div>")]
    [InlineData("<p>a[]</p>", "<p>a[]</p>")]
    [InlineData("<ul><li><h1>a[]</h1></li></ul>", "<ul><li>a[]</li></ul>")]
    public void CreatesNormalText(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetParagraphStyle(ParagraphStyle.Normal));
    }

    [Theory]
    [InlineData("<div>[a</div><div>&nbsp;b]</div><div>c</div>", "<pre>[a<br> b]</pre><div>c</div>")]
    [InlineData("<div>[a</div><div><br></div><div>b]</div>", "<pre>[a<br><br>b]</pre>")]
    public void CreatesPreformattedText(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetParagraphStyle(ParagraphStyle.Preformatted));
    }

    [Theory]
    [InlineData("<div>[a</div><div>b]</div>", Quote + "<div>[a</div><div>b]</div></blockquote>")]
    [InlineData("<ul><li>a[]</li></ul>", Quote + "<ul><li>a[]</li></ul></blockquote>")]
    [InlineData("<blockquote><div>a</div><div>b[]</div><div>c</div></blockquote>", "<blockquote><div>a</div></blockquote><div>b[]</div><blockquote><div>c</div></blockquote>")]
    public void TogglesQuote(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ToggleQuote);
    }

    // Outside of email, a quote is a plain element. In a plain text, its margins would become empty
    // lines.
    [Theory]
    [InlineData(true, "<blockquote>")]
    [InlineData(false, Quote)]
    public void QuoteCanBePlain(bool allowsFormatting, string expectedStart)
    {
        using var message = new EditedMessage("<div>a[]</div><div>b</div>");
        message.Options.UseCiteQuotes = false;
        message.Options.AllowFormatting = allowsFormatting;
        message.Check(expectedStart + "<div>a[]</div></blockquote><div>b</div>", EditCommands.ToggleQuote);
    }

    [Theory]
    [InlineData("<blockquote>a[]b</blockquote>", "<blockquote>a</blockquote><div>[]<br></div><blockquote>b</blockquote>")]
    [InlineData("<blockquote><div>[]a</div></blockquote>", "<div>[]<br></div><blockquote><div>a</div></blockquote>")]
    [InlineData("<blockquote><div>a[]</div></blockquote>", "<blockquote><div>a</div></blockquote><div>[]<br></div>")]
    [InlineData("<blockquote>a<blockquote>b[]<br>c</blockquote></blockquote>", "<blockquote>a<blockquote>b</blockquote></blockquote><div>[]<br></div><blockquote><blockquote>c</blockquote></blockquote>")]
    [InlineData("<blockquote><div>a</div><div>[]<br></div><div>b</div></blockquote>", "<blockquote><div>a</div></blockquote><div>[]<br></div><blockquote><div>b</div></blockquote>")]
    [InlineData("<blockquote><table><tbody><tr><td><div>a[]b</div></td></tr></tbody></table></blockquote>", "<blockquote><table><tbody><tr><td><div>a</div><div>[]b</div></td></tr></tbody></table></blockquote>")]
    public void EnterSplitsQuote(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertParagraph);
    }

    [Fact]
    public void EnterCanStayInQuote()
    {
        using var message = new EditedMessage("<blockquote><div>a[]b</div></blockquote>");
        message.Options.SplitQuotes = false;
        message.Check("<blockquote><div>a</div><div>[]b</div></blockquote>", EditCommands.InsertParagraph);

        using var otherMessage = new EditedMessage("<blockquote><div>a[]</div><div>b</div></blockquote>");
        otherMessage.Options.SplitQuotes = false;
        otherMessage.Check(
            "<blockquote><div>a</div></blockquote><div>[]<br></div><blockquote><div>b</div></blockquote>",
            EditCommands.InsertParagraph,
            EditCommands.InsertParagraph);
    }

    [Theory]
    [InlineData("<blockquote><div>a</div><div>[]b</div></blockquote>", "<blockquote><div>a</div></blockquote><div>[]b</div>")]
    [InlineData("<blockquote>a<blockquote>[]b</blockquote></blockquote>", "<blockquote>a<div>[]b</div></blockquote>")]
    public void BackspaceLeavesQuote(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.DeleteBackward);
    }

    [Fact]
    public void NewLinesHaveDefaultFont()
    {
        using var message = new EditedMessage("<blockquote><div>a[]b</div></blockquote>");
        message.Options.DefaultFormats.Add(InheritedFormat.Font, "Arial, sans-serif");
        message.Options.DefaultFormats.Add(InheritedFormat.Size, "11pt");
        message.Check(
            "<blockquote><div>a</div></blockquote><div style=\"font-family: Arial, sans-serif; font-size: 11pt\">x</div>"
            + "<div style=\"font-family: Arial, sans-serif; font-size: 11pt\">[]<br></div><blockquote><div>b</div></blockquote>",
            EditCommands.InsertParagraph,
            EditCommands.InsertText("x"),
            EditCommands.InsertParagraph);
    }
}
