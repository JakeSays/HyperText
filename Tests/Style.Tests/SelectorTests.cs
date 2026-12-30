using HyperText.Dom;
using Xunit;

namespace HyperText.Style.Tests;

// Selectors that depend on more than the element and its ancestors
public sealed class SelectorTests
{
    private const string Match = "7px";
    private const string NoMatch = "auto";

    [Theory]
    [InlineData("de", "de", true)]
    [InlineData("de", "de-CH", true)]
    [InlineData("de", "den", false)]
    [InlineData("fr, de", "de", true)]
    [InlineData("'*-CH'", "de-CH", true)]
    [InlineData("'*-CH'", "de-Latn-CH", true)]
    [InlineData("'*-CH'", "de-DE", false)]
    [InlineData("\\*-CH", "de-CH", true)]
    [InlineData("'de-DE'", "de-Latn-DE-1996", true)]
    [InlineData("'de-DE'", "de-x-DE", false)]
    [InlineData("'de-*-DE'", "de-DE", false)]
    [InlineData("'de-*-DE'", "de-Latn-DE", true)]
    [InlineData("''", "", true)]
    [InlineData("'*'", "", false)]
    [InlineData("'*'", "en", true)]
    [InlineData("de", "de_DE", false)]
    [InlineData("'de-'", "de", false)]
    public void ComparesLanguages(string range, string language, bool expected)
    {
        AssertMatch($":lang({range})", $"<div lang='{language}'><p id=p>text</p></div>", expected);
    }

    // Many messages only define their language in the head.
    [Theory]
    [InlineData("<meta http-equiv=Content-Language content=de>", "", true)]
    [InlineData("<meta http-equiv=Content-Language content=fr><meta http-equiv=content-language content=de-AT>", "", true)]
    [InlineData("<meta http-equiv=Content-Language content=de>", "lang=fr", false)]
    [InlineData("<meta http-equiv=Content-Language content=fr>", "lang=de", true)]
    [InlineData("<meta name=Content-Language content=de>", "", false)]
    [InlineData("", "", false)]
    public void DocumentHasLanguage(string head, string attributes, bool expected)
    {
        AssertMatch(":lang(de)", $"<p id=p {attributes}>text</p>", expected, head);
    }

    [Fact]
    public void LanguageOfDocumentCanChange()
    {
        using var document = new StyledDocument("<meta id=m http-equiv=content-language content=fr><style>:lang(de) { width: 7px }</style><p id=p>text</p>");
        Assert.Equal("fr", GetLocale(document));
        document.Find("m").SetAttribute(HtmlAttribute.Content, "de");
        document.Update();

        Assert.Equal(Match, document.GetValue("p", "width"));
        Assert.Equal("de", GetLocale(document));
    }

    // From the inside, only some selectors can find the element around a shadow tree.
    [Theory]
    [InlineData(":host", true)]
    [InlineData(":host:host", true)]
    [InlineData("div:host", false)]
    [InlineData(":host.box", false)]
    [InlineData("*:host", false)]
    [InlineData("*", false)]
    [InlineData(":host(.box)", true)]
    [InlineData(":host(div.box)", true)]
    [InlineData(":host(.other)", false)]
    [InlineData(":is(:host, aside)", true)]
    [InlineData(":not(:not(:host))", true)]
    [InlineData(":not(aside)", false)]
    [InlineData(":not(.foo:host)", false)]
    [InlineData(":not(:host(.other))", true)]
    [InlineData(":not(:host > .foo)", false)]
    [InlineData(":is(:not(body) > :host)", false)]
    [InlineData(":host:not(body)", false)]
    [InlineData(":host:has(.inner)", true)]
    [InlineData(":host:has(.outer)", false)]
    [InlineData(":has(.inner)", false)]
    [InlineData(":host-context(body)", true)]
    public void HostHasHiddenFeatures(string selector, bool expected)
    {
        const string Inner = "<p class=inner id=i>text</p><slot></slot>";
        using var document = new StyledDocument(
            $"<div id=h class=box><template shadowrootmode=open><style>{selector} {{ height: 7px }} {selector} p {{ width: 7px }}</style>{Inner}</template>"
            + "<b class=outer>text</b></div>");
        var paragraph = document.Find("h").ShadowRoot!.FindElementById("i")!;
        var value = expected
            ? Match
            : NoMatch;

        Assert.Equal(value, document.GetValue("h", "height"));
        Assert.Equal(value, document.Engine.GetStyle(paragraph).Style.GetResolvedValue(HyperText.Css.CssPropertyId.Width).ToString());
    }

    [Fact]
    public void LinkEndsWithAttribute()
    {
        using var document = new StyledDocument("<style>:any-link { height: 7px } :any-link + span { width: 7px }</style><a id=a href=x>text</a><span id=s>text</span>");
        Assert.Equal(Match, document.GetValue("s", "width"));
        document.Find("a").RemoveAttribute("href");
        document.Update();

        Assert.Equal(NoMatch, document.GetValue("a", "height"));
        Assert.Equal(NoMatch, document.GetValue("s", "width"));
    }

    private static void AssertMatch(string selector, string markup, bool expected, string head = "")
    {
        using var document = new StyledDocument($"{head}<style>p{selector} {{ width: 7px }}</style>{markup}");
        var width = expected
            ? Match
            : NoMatch;
        Assert.Equal(width, document.GetValue("p", "width"));
    }

    private static string GetLocale(StyledDocument document)
    {
        return document.Engine.GetStyle(document.Find("p")).Style.Font.WebkitLocale.ToString()!.Trim('"');
    }
}
