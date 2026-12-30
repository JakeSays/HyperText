using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class TextDocumentTests
{
    [Theory]
    [InlineData("\n<b>a</b> &amp;\r\nb", "\n<b>a</b> &amp;\nb")]
    [InlineData("</pre>", "</pre>")]
    [InlineData("a\0b", "a\uFFFDb")]
    public void NothingIsMarkup(string text, string expected)
    {
        var document = Parse(text);
        Assert.Equal(DocumentMode.NoQuirks, document.Mode);
        var preformatted = Assert.IsType<PreformattedElement>(document.Body?.FirstChild);
        Assert.Equal(HtmlTag.Pre, preformatted.Tag);
        Assert.Equal("word-wrap: break-word; white-space: pre-wrap;", preformatted.GetAttribute(HtmlAttribute.Style));
        var node = Assert.IsType<Text>(preformatted.FirstChild);
        Assert.Equal(expected, node.Data);
        Assert.Null(node.NextSibling);
    }

    [Fact]
    public void AnEmptyFileHasAnEmptyBody()
    {
        var document = Parse("");
        Assert.Equal(DocumentMode.NoQuirks, document.Mode);
        Assert.Equal("| <html>\n|   <head>\n|   <body>", TreeLog.Describe(document));
    }

    private static Document Parse(string text)
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        var result = parser.ParseText(text, CancellationToken.None);
        Assert.Equal(HtmlParseOutcome.Complete, result.Outcome);
        TreeCheck.Run(result.Document);
        return result.Document;
    }
}
