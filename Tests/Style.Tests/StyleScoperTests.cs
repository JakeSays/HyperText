using System.Linq;
using HyperText.Dom;
using HyperText.Parsing;
using HyperText.Style.Environment;
using HyperText.Style.Scoping;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Style.Tests;

public sealed class StyleScoperTests
{
    private const string Html = "<html class=\"a\" lang=\"en\"><body class=\"b\"><p class=\"c\">x</p></body></html>";

    [Theory]
    [InlineData("p", ".q p")]
    [InlineData("p, .c > b", ".q p, .q .c > b")]
    [InlineData("p::before", ".q p::before")]
    // The two outermost elements become others, and every selector gets the weight of one class.
    [InlineData("html", "div.q")]
    [InlineData("body", ".q > div")]
    [InlineData("html body", "div.q > div")]
    [InlineData("html > body p", "div.q > div p")]
    [InlineData("html p", "div.q p")]
    [InlineData("body.b p", ".q > div.b p")]
    [InlineData("html.a[lang] p", "div.q.a[lang] p")]
    [InlineData(":root", ".q.q")]
    [InlineData("html:root", "div.q.q")]
    [InlineData("HTML BODY", "div.q > div")]
    // These also match the outermost element.
    [InlineData("*", ".q *, *.q")]
    [InlineData(".a p", ".q .a p, .q.a p")]
    [InlineData("[lang]", ".q [lang], .q[lang]")]
    [InlineData("*::before", ".q ::before, .q::before")]
    [InlineData("[lang] > body p", ".q [lang] > body p, .q[lang] > div p")]
    [InlineData(".b", ".q .b")]
    [InlineData(":is(html, body)", ".q :is(div.q, .q > div), .q:is(div.q, .q > div)")]
    [InlineData("p:not(body p)", ".q p:not(.q > div p)")]
    public void SelectorsApplyToOneElement(string selector, string expected)
    {
        Assert.Equal(expected + " { color: red }\n", Scope(selector + " { color: red }"));
    }

    [Theory]
    [InlineData("p{color:red}@media (max-width: 400px){p{color:blue}}", ".q p {color:red}\n@media (max-width: 400px){\n.q p {color:blue}\n}\n")]
    [InlineData("@supports (display: grid) { @layer a { p{} } }", "@supports (display: grid) {\n@layer a {\n.q p {}\n}\n}\n")]
    [InlineData("p { color: red; b & { color: blue } }", ".q p { color: red; b & { color: blue } }\n")]
    [InlineData("@scope (body) to (b) { i { color: red } }", "@scope (.q > div) to (b) { i { color: red } }\n")]
    [InlineData("@scope { i { color: red } }", "")]
    [InlineData("@keyframes a { from { top: 0 } }", "@keyframes a { from { top: 0 } }\n")]
    // This would change the whole other document.
    [InlineData("@page { margin: 0 }", "")]
    // Only valid rules remain, but with all of their declarations.
    [InlineData("p { mso-line-height-rule: exactly; *zoom: 1; color: red\\9 }", ".q p { mso-line-height-rule: exactly; *zoom: 1; color: red\\9 }\n")]
    [InlineData("_:-future, p { color: red } b { color: blue }", ".q b { color: blue }\n")]
    [InlineData("@media (max-width: 9px) { p:unknown { color: red } b { color: blue } }", "@media (max-width: 9px) {\n.q b { color: blue }\n}\n")]
    [InlineData("@unknown { p { color: red } }", "")]
    [InlineData("<!-- p { color: red } -->", ".q p { color: red }\n")]
    // Everything that is open ends there.
    [InlineData("@media screen { p { width: calc(1px + (2px", "@media screen {\n.q p { width: calc(1px + (2px))}\n}\n")]
    [InlineData("p { content: \"a", ".q p { content: \"a\"}\n")]
    [InlineData("p { color: red /* } b { color: blue }", ".q p { color: red  }\n")]
    [InlineData("p { background: url(a.png", ".q p { background: url(\"a.png\")}\n")]
    [InlineData("p { co/* secret */lor/**/: red }", ".q p { co lor : red }\n")]
    [InlineData("p { content: \"<\\/style>\" }", ".q p { content: \"<\\/style>\" }\n")]
    // The place would depend on the window.
    [InlineData("p { position: fixed; content: fixed }", ".q p { position: absolute; content: fixed }\n")]
    [InlineData("p { POSITION : /**/ Fixed !important }", ".q p { POSITION :   absolute !important }\n")]
    public void RulesKeepTheirText(string text, string expected)
    {
        Assert.Equal(expected, Scope(text));
    }

    [Theory]
    [InlineData("p { background: url(b.png) }", ".q p { background: url(\"https://a.example/b.png\") }\n")]
    [InlineData("p { background: URL( 'b.png' ) }", ".q p { background: URL( \"https://a.example/b.png\" ) }\n")]
    [InlineData("p { background: image-set('b.png' 1x) }", ".q p { background: image-set(\"https://a.example/b.png\" 1x) }\n")]
    [InlineData("p { background: url(cid:b) } b { clip-path: url(#c) }", ".q p { background: url(\"cid:b\") }\n.q b { clip-path: url(\"#c\") }\n")]
    [InlineData("p { background: url(javascript:run) }", ".q p { background: url(\"\") }\n")]
    [InlineData("@font-face { font-family: f; src: local(f), url(f.woff) format('woff') }", "@font-face { font-family: f; src: local(f), url(\"https://a.example/f.woff\") format('woff') }\n")]
    public void AddressesAreAbsolute(string text, string expected)
    {
        Assert.Equal(expected, Scope(text, address: "https://a.example/"));
    }

    // The other document has a root element with another font.
    [Theory]
    [InlineData("html { font-size: 10px } p { margin: 2rem -1.5rem }", ".q p { margin: 20px -15px }")]
    [InlineData("html { font-size: 10px } @media (min-width: 40rem) { p { margin: 2rem } }", "@media (min-width: 40rem) {\n.q p { margin: 20px }")]
    [InlineData("html { font-size: 16px } p { margin: 2rem }", ".q p { margin: 2rem }")]
    public void RootUnitsBecomePixels(string text, string expected)
    {
        Assert.Contains(expected, Scope(text));
    }

    [Fact]
    public void ImportedRulesReplaceTheReference()
    {
        const string Text = "@import url(b.css) layer(c) supports(display: grid) screen; @import 'missing.css'; p { color: red }";
        var document = Parse(Html, "https://a.example/");
        using var engine = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));
        document.Head!.AppendChild(document.CreateElement(HtmlTag.Style)).TextContent = Text;
        engine.AddExternalSheet("https://a.example/b.css", "@import 'b.css'; @namespace a url(b); i { background: url(d/e.png) }");
        var sheet = engine.FindSheets()[0].Sheet;
        const string Expected = "@media screen {\n@supports (display: grid) {\n@layer c {\n";
        var result = new StyleScoper(engine, "q").Write(sheet);
        Assert.StartsWith(Expected, result);
        Assert.Contains(".q i { background: url(\"https://a.example/d/e.png\") }\n", result);
        Assert.EndsWith("}}}\n.q p { color: red }\n", result);
        Assert.DoesNotContain("@namespace", result);
    }

    [Fact]
    public void BodyAttributesBecomeARule()
    {
        var document = Parse("<body bgcolor=\"#ff0000\" text=\"blue\">x</body>", null);
        using var engine = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));
        Assert.Equal(".q > div {background-color: #ff0000; color: #0000ff}\n", new StyleScoper(engine, "q").WriteBodyAttributes(document.Body!));
    }

    // The rules have the same effect on the copy as on the original.
    [Theory]
    [InlineData("p { color: red } body p { color: blue } .c { color: green }")]
    [InlineData("* { color: red } p { color: blue }")]
    [InlineData(".a .c { color: red } html p { color: blue }")]
    [InlineData("body.b { color: red } .b { color: blue }")]
    [InlineData(":root { color: red } html.a { color: blue }")]
    [InlineData("html body p { color: red } .b p { color: blue }")]
    [InlineData("[lang=en] > body > p { color: red } p { color: blue }")]
    public void StylesStay(string text)
    {
        var original = Parse(Html, null);
        original.Head!.AppendChild(original.CreateElement(HtmlTag.Style)).TextContent = text;
        using var engine = new StyleEngine(original, new StyleEnvironment(new MediaEnvironment()));
        var scopedText = new StyleScoper(engine, "q").Write(engine.FindSheets()[0].Sheet);
        const string Copy = "<p>new</p><div class=\"q a\" lang=\"en\"><div class=\"b\"><p class=\"c\">x</p></div></div>";
        var copy = Parse($"<style>{scopedText}</style>{Copy}", null);
        using var copyEngine = new StyleEngine(copy, new StyleEnvironment(new MediaEnvironment()));
        Assert.Equal(FindColor(engine, original, "p"), FindColor(copyEngine, copy, ".c"));
        Assert.Equal(FindColor(engine, original, "body"), FindColor(copyEngine, copy, ".b"));
        Assert.Equal(FindColor(engine, original, "html"), FindColor(copyEngine, copy, ".q"));

        // The new text does not change.
        Assert.Equal("rgb(0, 0, 0)", FindColor(copyEngine, copy, "p"));
        Assert.Equal("rgb(0, 0, 0)", FindColor(copyEngine, copy, "body"));
    }

    private static string FindColor(StyleEngine engine, Document document, string selector)
    {
        return engine.GetStyle(document.QuerySelector(selector)!).Style.TextColor.ToString();
    }

    private static string Scope(string text, string? address = null)
    {
        var document = Parse(Html, address);
        document.Head!.AppendChild(document.CreateElement(HtmlTag.Style)).TextContent = text;
        using var engine = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));
        return new StyleScoper(engine, "q").Write(engine.FindSheets().Single().Sheet);
    }

    private static Document Parse(string markup, string? address)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument("<!DOCTYPE html>" + markup, TestContext.Current.CancellationToken).Document;
        if (address is not null)
        {
            document.Address = address;
        }

        return document;
    }
}
