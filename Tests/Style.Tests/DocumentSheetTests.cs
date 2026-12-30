using System.Linq;
using HyperText.Css.ObjectModel;
using HyperText.Dom;
using HyperText.Parsing;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Style.Tests;

// The style sheets and "style" attributes of a document as objects that an application changes
public sealed class DocumentSheetTests
{
    [Fact]
    public void ChangeIsInElement()
    {
        var document = Parse("<style>\n  p { color: red }\n</style><p>Text");
        using var styles = new DocumentStyles(document);
        var element = document.QuerySelector("style")!;
        var paragraph = document.QuerySelector("p")!;
        Assert.Equal("rgb(255, 0, 0)", styles.GetValue(paragraph, "color"));
        var styleSheet = element.StyleSheet!;
        Assert.Same(styleSheet, element.StyleSheet);
        Assert.Same(element, styleSheet.OwnerElement);
        Assert.Null(styleSheet.Address);
        Assert.True(styleSheet.Rules[0].Style!.SetValue("color", "blue"));
        Assert.Equal("rgb(0, 0, 255)", styles.GetValue(paragraph, "color"));
        Assert.NotNull(styleSheet.AddRule("p { margin: 1px }"));
        Assert.Equal("1px", styles.GetValue(paragraph, "margin"));
        Assert.Equal("<style>\n  p { color: blue }\n  p { margin: 1px }\n</style>", element.OuterHtml);
    }

    // The rules follow a change of the text by somebody else, and most objects stay.
    [Fact]
    public void RulesFollowElement()
    {
        var document = Parse("<style>a { } p { color: red } b { }</style>");
        var element = document.QuerySelector("style")!;
        var styleSheet = element.StyleSheet!;
        var rules = styleSheet.Rules;
        element.TextContent = "a { } p { color: blue } b { }";
        Assert.Equal("blue", rules[1].Style!.FindValue("color"));
        Assert.Equal(rules, styleSheet.Rules);
        element.TextContent = "a { } i { } p { color: green } b { }";
        Assert.Equal(4, styleSheet.Rules.Length);
        Assert.Same(rules[0], styleSheet.Rules[0]);
        Assert.Same(rules[2], styleSheet.Rules[3]);
        Assert.Null(rules[1].Parent);
        Assert.Equal("blue", rules[1].Style!.FindValue("color"));
        element.TextContent = "";
        Assert.Empty(styleSheet.Rules);
        Assert.Null(rules[0].StyleSheet);
    }

    // The text would end the element after saving the document.
    [Theory]
    [InlineData("content", "'</style><script>'", "\"</style><script>\"")]
    [InlineData("--a", "< /**/ '</STYLE>'", "< /**/ '<\\/STYLE>'")]
    public void EndTagIsProtected(string name, string value, string expected)
    {
        var document = Parse("<style>p { color: red }</style>");
        var style = document.QuerySelector("style")!.StyleSheet!.Rules[0].Style!;
        Assert.True(style.SetValue(name, value));
        Assert.Equal(expected, style.FindValue(name));
        var copy = Parse(document.DocumentElement!.OuterHtml);
        Assert.Equal(expected, copy.QuerySelector("style")!.StyleSheet!.Rules[0].Style!.FindValue(name));
        Assert.Null(copy.QuerySelector("script"));
    }

    [Theory]
    [InlineData("<style type='text/plain'>p { }</style>", "style", false)]
    [InlineData("<style type='TEXT/CSS'>p { }</style>", "style", true)]
    [InlineData("<svg><style>p { }</style></svg>", "style", true)]
    [InlineData("<p>p { }", "p", false)]
    public void OnlyStyleElementsHaveStyleSheet(string html, string selector, bool expected)
    {
        Assert.Equal(expected, Parse(html).QuerySelector(selector)!.StyleSheet is not null);
    }

    [Fact]
    public void AttributeChanges()
    {
        var document = Parse("<p>Text");
        var element = document.QuerySelector("p")!;
        var style = element.InlineStyle;
        Assert.Empty(style.Declarations);
        Assert.False(style.RemoveValue("color"));
        Assert.True(style.SetValue("color", "red"));
        Assert.Equal("color: red", element.GetAttribute("style"));
        Assert.True(style.SetValue("margin", "0"));
        Assert.Equal("color: red; margin: 0", element.GetAttribute("style"));
        Assert.True(style.SetValue("color", "blue", true));
        Assert.Equal("color: blue !important; margin: 0", element.GetAttribute("style"));
        Assert.False(style.SetValue("color", "error"));
        Assert.True(style.RemoveValue("color"));
        Assert.Equal("margin: 0", element.GetAttribute("style"));
        Assert.True(style.RemoveValue("margin"));
        Assert.Null(element.GetAttribute("style"));
        element.SetAttribute("style", "top: 0; error");
        Assert.Equal("0px", style.FindValue("top"));
        Assert.True(style.SetValue("left", "0"));
        Assert.Equal("top: 0; left: 0; error", element.GetAttribute("style"));
    }

    [Fact]
    public void AttributeFollowsQuirksMode()
    {
        Assert.False(Parse("<!DOCTYPE html><p>").QuerySelector("p")!.InlineStyle.SetValue("width", "5"));
        Assert.True(Parse("<p>").QuerySelector("p")!.InlineStyle.SetValue("width", "5"));
    }

    [Fact]
    public void LinkedStyleSheetsAreFound()
    {
        var document = Parse("""
            <base href="https://example.com/">
            <link rel=stylesheet href=a.css>
            <style>@import "b.css"; p { color: red }</style>
            <link rel=stylesheet href=missing.css>
            <link rel=stylesheet href=a.css>
            <p>Text
            """);
        using var styles = new DocumentStyles(document);
        styles.AddStyleSheet("https://example.com/a.css", "p { top: 1px }");
        styles.AddStyleSheet("https://example.com/b.css", "@import 'c.css'; @import 'a.css'; p { left: 1px; margin: 1px }");
        styles.AddStyleSheet("https://example.com/c.css", "@import 'b.css'; p { right: 1px }");
        var styleSheets = styles.FindStyleSheets();
        string?[] expected = ["https://example.com/a.css", "https://example.com/c.css", "https://example.com/b.css", null];
        Assert.Equal(expected, styleSheets.Select(static styleSheet => styleSheet.Address));
        Assert.Equal(["link", null, null, "style"], styleSheets.Select(static styleSheet => styleSheet.OwnerElement?.Name.LocalName));
        Assert.Equal(styleSheets, styles.FindStyleSheets());

        var paragraph = document.QuerySelector("p")!;
        Assert.Equal("1px", styles.GetValue(paragraph, "margin"));
        Assert.True(styleSheets[2].Rules[2].Style!.SetValue("margin", "2px"));
        Assert.Equal("2px", styles.GetValue(paragraph, "margin"));
        Assert.Contains("margin: 2px", styleSheets[2].ToString());

        // A new text of the application replaces the change.
        styles.AddStyleSheet("https://example.com/b.css", "p { margin: 3px }");
        Assert.Equal("3px", styleSheets[2].Rules[0].Style!.FindValue("margin"));
        Assert.Equal(3, styles.FindStyleSheets().Length);
    }

    // The place of the element in the document does not matter.
    [Fact]
    public void NewElementHasStyleSheet()
    {
        var document = Parse("<p>Text");
        var element = document.CreateElement("style");
        Assert.NotNull(element.StyleSheet!.AddRule("p { color: red }"));
        document.Head!.AppendChild(element);
        using var styles = new DocumentStyles(document);
        Assert.Equal("rgb(255, 0, 0)", styles.GetValue(document.QuerySelector("p")!, "color"));
        Assert.Same(element.StyleSheet, Assert.Single(styles.FindStyleSheets()));
    }

    private static Document Parse(string html)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(html, TestContext.Current.CancellationToken).Document;
    }
}
