using System;
using System.Linq;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Parsing;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Style.Tests;

// The styles of a document for applications that only use the libraries
public sealed class DocumentStylesTests
{
    [Theory]
    [InlineData("color", "rgb(255, 0, 0)")]
    [InlineData("COLOR", "rgb(255, 0, 0)")]
    [InlineData("font-size", "20px")]
    [InlineData("width", "50%")]
    [InlineData("height", "auto")]
    [InlineData("display", "block")]
    [InlineData("background-color", "rgb(0, 128, 0)")]
    [InlineData("margin-left", "0px")]
    [InlineData("margin-inline-start", "7px")]
    [InlineData("margin", "20px 7px 20px 0px")]
    [InlineData("font", "20px \"Times New Roman\"")]
    [InlineData("word-wrap", "anywhere")]
    [InlineData("-webkit-box-shadow", "none")]
    [InlineData("--accent", "red")]
    [InlineData("--typed", "96px")]
    [InlineData("--tint", "rgb(0, 255, 0)")]
    [InlineData("--missing", "")]
    public void ValueIsComputed(string property, string expected)
    {
        var document = Parse("""
            <!DOCTYPE html>
            <style>
                @property --typed { syntax: "<length>"; inherits: false; initial-value: 1in; }
                @property --tint { syntax: "<color>"; inherits: true; initial-value: lime; }
                body { font-size: 10px; --accent: red }
                p { color: var(--accent); font-size: 2em; margin-inline-start: 7px; overflow-wrap: anywhere }
                div p { color: blue }
            </style>
            <table><tr><td bgcolor=green><p id=a dir=rtl style="width: 50%; background: inherit">Text</table>
            """);
        using var styles = new DocumentStyles(document);
        Assert.Equal(expected, styles.GetValue(Find(document, "a"), property));
    }

    [Fact]
    public void ValueFollowsDocument()
    {
        var document = Parse("<style>.b { color: blue } :empty { opacity: 0.5 }</style><p id=a>Text");
        using var styles = new DocumentStyles(document);
        var element = Find(document, "a");
        Assert.Equal("rgb(0, 0, 0)", styles.GetValue(element, "color"));
        element.SetAttribute("class", "b");
        Assert.Equal("rgb(0, 0, 255)", styles.GetValue(element, "color"));
        element.TextContent = "";
        Assert.Equal("0.5", styles.GetValue(element, "opacity"));
        document.QuerySelector("style")!.TextContent = "p { color: lime }";
        Assert.Equal("rgb(0, 255, 0)", styles.GetValue(element, "color"));
        var child = document.CreateElement("b");
        element.Append(child);
        Assert.Equal("700", styles.GetValue(child, "font-weight"));
        Assert.Equal("1", styles.GetValue(element, "opacity"));
    }

    [Fact]
    public void OptionsDescribeWindowAndUser()
    {
        var document = Parse("""
            <style>
                p { width: 10vw; color: light-dark(red, blue) }
                @media (max-width: 500px) { p { opacity: 0.1 } }
                @media print { p { opacity: 0.2 } }
                @media (prefers-reduced-motion) { p { opacity: 0.3 } }
                @media screen and (min-resolution: 2x) { p { opacity: 0.4 } }
                :root { color-scheme: light dark }
            </style><p id=a>Text
            """);
        using var styles = new DocumentStyles(document, new DocumentStyleOptions { Width = 1000, UserStyleSheet = "p { height: 5px; width: 1px }" });
        var element = Find(document, "a");
        Assert.Equal("100px", styles.GetValue(element, "width"));
        Assert.Equal("5px", styles.GetValue(element, "height"));
        Assert.Equal("1", styles.GetValue(element, "opacity"));
        Assert.Equal("rgb(255, 0, 0)", styles.GetValue(element, "color"));
        Assert.Equal("16px", styles.GetValue(element, "font-size"));

        styles.ChangeOptions(new DocumentStyleOptions { Width = 400, DefaultFontSize = 20, UseDarkColors = true });
        Assert.Equal("40px", styles.GetValue(element, "width"));
        Assert.Equal("auto", styles.GetValue(element, "height"));
        Assert.Equal("0.1", styles.GetValue(element, "opacity"));
        Assert.Equal("rgb(0, 0, 255)", styles.GetValue(element, "color"));
        Assert.Equal("20px", styles.GetValue(element, "font-size"));

        styles.ChangeOptions(new DocumentStyleOptions { UsePrintStyles = true });
        Assert.Equal("0.2", styles.GetValue(element, "opacity"));
        styles.ChangeOptions(new DocumentStyleOptions { ReduceMotion = true });
        Assert.Equal("0.3", styles.GetValue(element, "opacity"));
        styles.ChangeOptions(new DocumentStyleOptions { PixelRatio = 2 });
        Assert.Equal("0.4", styles.GetValue(element, "opacity"));
    }

    [Fact]
    public void ApplicationSuppliesLinkedStyleSheets()
    {
        var document = Parse("<link rel=stylesheet href=a.css><link rel=stylesheet href='https://b.example/b.css'><p id=a>Text");
        document.Address = "https://a.example/pages/page.html";
        using var styles = new DocumentStyles(document);
        var element = Find(document, "a");
        Assert.Equal(["https://a.example/pages/a.css", "https://b.example/b.css"], styles.FindMissingStyleSheets().Order());
        Assert.Equal("rgb(0, 0, 0)", styles.GetValue(element, "color"));

        styles.AddStyleSheet("https://a.example/pages/a.css", "@import 'more/c.css'; p { color: red }");
        styles.AddStyleSheet("https://b.example/b.css", null);
        Assert.Equal("rgb(255, 0, 0)", styles.GetValue(element, "color"));
        Assert.Equal(["https://a.example/pages/more/c.css"], styles.FindMissingStyleSheets());

        // The byte 0xE4 is a letter in this encoding.
        styles.AddStyleSheet("https://a.example/pages/more/c.css", [.. "@charset \"windows-1252\"; p { quotes: '"u8, 0xE4, .. "' 'b' }"u8], null);
        Assert.Equal("\"\u00E4\" \"b\"", styles.GetValue(element, "quotes"));
        Assert.Empty(styles.FindMissingStyleSheets());
    }

    [Fact]
    public void PartsHaveStylesOfTheirOwn()
    {
        var document = Parse("""
            <style>p::before { content: "x"; color: red } input::placeholder { color: lime } input::-webkit-slider-thumb { opacity: 0.5 }</style>
            <p id=a>Text</p><input id=b placeholder=x><input id=c type=range><b id=d>Text</b>
            """);
        using var styles = new DocumentStyles(document);
        Assert.Equal("rgb(255, 0, 0)", styles.FindPartValue(Find(document, "a"), "::before", "color"));
        Assert.Equal("\"x\"", styles.FindPartValue(Find(document, "a"), ":BEFORE", "content"));
        Assert.Equal("rgb(0, 255, 0)", styles.FindPartValue(Find(document, "b"), "::placeholder", "color"));
        Assert.Equal("0.5", styles.FindPartValue(Find(document, "c"), "::-webkit-slider-thumb", "opacity"));
        Assert.Equal("0px", styles.FindPartValue(Find(document, "a"), "::before", "padding"));
        Assert.Null(styles.FindPartValue(Find(document, "d"), "::before", "color"));
        Assert.Null(styles.FindPartValue(Find(document, "d"), "::other", "color"));
    }

    [Fact]
    public void ColorFieldUnderstandsColorsOfCss()
    {
        var document = Parse("<input id=a type=color value=red>");
        var field = (InputElement)Find(document, "a");
        Assert.Equal("#000000", field.Value);
        using var styles = new DocumentStyles(document);
        Assert.Equal("#ff0000", field.Value);
    }

    [Fact]
    public void EveryNameHasValue()
    {
        var document = Parse("<p id=a>Text");
        using var styles = new DocumentStyles(document);
        var element = Find(document, "a");
        Assert.True(DocumentStyles.PropertyNames.Length > 400);
        Assert.Contains("color", DocumentStyles.PropertyNames);
        Assert.DoesNotContain("margin", DocumentStyles.PropertyNames);
        Assert.DoesNotContain("margin-inline-start", DocumentStyles.PropertyNames);
        Assert.All(DocumentStyles.PropertyNames, name => Assert.NotEqual("", styles.GetValue(element, name)));
    }

    // The work can go on after a cancellation.
    [Fact]
    public void LargeUpdateCanBeCanceled()
    {
        const int Count = 2000;
        var document = Parse("<style>b { color: red }</style>" + string.Concat(Enumerable.Repeat("<b>a</b>", Count)) + "<b id=a>Text");
        using var styles = new DocumentStyles(document);
        Assert.Throws<OperationCanceledException>(() => styles.Update(new CancellationToken(true)));
        styles.Update(TestContext.Current.CancellationToken);
        Assert.Equal("rgb(255, 0, 0)", styles.GetValue(Find(document, "a"), "color"));
    }

    [Fact]
    public void WrongUseIsReported()
    {
        var document = Parse("<p id=a>Text");
        var styles = new DocumentStyles(document);
        var element = Find(document, "a");
        Assert.Contains("does not exist", Assert.Throws<ArgumentException>(() => styles.GetValue(element, "colour")).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => styles.GetValue(document.CreateElement("p"), "color"));
        Assert.Throws<ArgumentException>(() => styles.GetValue(Find(Parse("<p id=a>"), "a"), "color"));
        Assert.Throws<ArgumentOutOfRangeException>(() => styles.ChangeOptions(new DocumentStyleOptions { Width = -1 }));

        // Another object can only follow after the first one.
        Assert.Throws<InvalidOperationException>(() => new DocumentStyles(document));
        styles.Dispose();
        styles.Dispose();
        Assert.Throws<ObjectDisposedException>(() => styles.GetValue(element, "color"));
        using var others = new DocumentStyles(document, new DocumentStyleOptions { DefaultFontSize = 30 });
        Assert.Equal("30px", others.GetValue(element, "font-size"));
    }

    private static Document Parse(string html)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(html, TestContext.Current.CancellationToken).Document;
    }

    private static Element Find(Document document, string id)
    {
        return document.FindElementById(id)!;
    }
}
