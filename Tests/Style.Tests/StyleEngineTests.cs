using System;
using System.Linq;
using System.Threading;
using HyperText.Css;
using HyperText.Css.Rules;
using HyperText.Dom;
using HyperText.Style.Values;
using Xunit;

namespace HyperText.Style.Tests;

public sealed class StyleEngineTests
{
    [Fact]
    public void HostAddsSheetOfLink()
    {
        using var document = new StyledDocument("<link rel=stylesheet href=a.css><p id=t>x");
        CheckRequest(document, "a.css", "https://example.com/a.css");

        document.Engine.AddExternalSheet("https://example.com/a.css", "p{color:red;background:url(b.png)}");

        Assert.Empty(document.Engine.ExternalSheets.MissingSheets);
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
        Assert.Equal("url(\"https://example.com/b.png\")", document.GetValue("t", "background-image"));
    }

    [Fact]
    public void HostAddsImportedSheets()
    {
        using var document = new StyledDocument("<style>@import 'css/a.css' layer(x) screen;p{width:1px}</style><p id=t>x");
        document.Engine.AddExternalSheet("https://example.com/css/a.css", "@import 'b.css';p{color:red;width:2px}");
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
        CheckRequest(document, "b.css", "https://example.com/css/b.css");

        document.Engine.AddExternalSheet("https://example.com/css/b.css", "p{height:3px;color:blue}");

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
        Assert.Equal("3px", document.GetValue("t", "height"));
        Assert.Equal("1px", document.GetValue("t", "width"));
    }

    [Fact]
    public void ImportOfItselfEnds()
    {
        using var document = new StyledDocument("<style>@import 'a.css';</style><p id=t>x");

        document.Engine.AddExternalSheet("https://example.com/a.css", "@import 'a.css';p{color:red}");

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Theory]
    [InlineData(0, "auto", "auto")]
    [InlineData(1, "1px", "auto")]
    [InlineData(2, "1px", "2px")]
    public void HostLimitsImports(int maximumImportDepth, string expectedWidth, string expectedHeight)
    {
        using var document = new StyledDocument("<style>@import 'a.css';</style><p id=t>x", new StyleOptions(maximumImportDepth: maximumImportDepth));
        document.Engine.AddExternalSheet("https://example.com/a.css", "@import 'b.css';p{width:1px}");
        document.Engine.AddExternalSheet("https://example.com/b.css", "p{height:2px}");
        Assert.Equal(expectedWidth, document.GetValue("t", "width"));
        Assert.Equal(expectedHeight, document.GetValue("t", "height"));
    }

    // Beyond the limit, elements only do not share their styles anymore.
    [Fact]
    public void LimitOfCacheDoesNotChangeStyles()
    {
        const string Html = "<style>p{color:red}i{color:lime}</style><p><i></i><i id=a></i></p><p id=b><i id=c></i></p>";
        using var document = new StyledDocument(Html, new StyleOptions(maximumCachedStyleCount: 1));
        Assert.Equal("rgb(0, 255, 0)", document.GetValue("a", "color"));
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("b", "color"));
        Assert.Equal("rgb(0, 255, 0)", document.GetValue("c", "color"));
    }

    [Fact]
    public void MissingSheetHasNoEffect()
    {
        using var document = new StyledDocument("<link rel=stylesheet href=a.css><p id=t>x");

        document.Engine.AddExternalSheet("https://example.com/a.css", null);

        Assert.Equal("rgb(0, 0, 0)", document.GetValue("t", "color"));
        Assert.Empty(document.Engine.ExternalSheets.MissingSheets);
    }

    [Theory]
    [InlineData("<link rel='alternate stylesheet' title=x href=a.css>")]
    [InlineData("<link rel=stylesheet href=''>")]
    [InlineData("<link rel=icon href=a.css>")]
    [InlineData("<link rel=stylesheet type=text/plain href=a.css>")]
    [InlineData("<link rel=stylesheet disabled href=a.css>")]
    public void OtherLinksAreNotSheets(string link)
    {
        using var document = new StyledDocument(link);

        Assert.Empty(document.Engine.ExternalSheets.MissingSheets);
    }

    [Fact]
    public void SheetOfHostHasLessWeight()
    {
        using var document = new StyledDocument("<style>p{color:red}</style><p id=t>x");

        document.Engine.ChangeUserSheet("#t{color:blue;width:4px;height:5px!important}p{height:6px}");
        document.Find("t").SetAttribute("style", "height:7px!important");

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
        Assert.Equal("4px", document.GetValue("t", "width"));
        Assert.Equal("5px", document.GetValue("t", "height"));
    }

    [Fact]
    public void SheetOfHostCanChange()
    {
        using var document = new StyledDocument("<p id=t>x");

        document.Engine.ChangeUserSheet("p{width:4px}");
        Assert.Equal("4px", document.GetValue("t", "width"));

        document.Engine.ChangeUserSheet("p{height:5px}");
        Assert.Equal("auto", document.GetValue("t", "width"));
        Assert.Equal("5px", document.GetValue("t", "height"));

        document.Engine.ChangeUserSheet(null);
        Assert.Equal("auto", document.GetValue("t", "height"));
    }

    // Counter styles, animations and fonts of the host also work in the document, unless this
    // defines them itself.
    [Fact]
    public void DefinitionsOfHostHaveLessWeight()
    {
        using var document = new StyledDocument(
            "<style>@counter-style both { symbols: 'd' } @keyframes both { 0% { top: 1px } } @font-face { font-family: f; src: url(d) }</style>");
        document.Engine.ChangeUserSheet(
            "@counter-style both { symbols: 'h' } @counter-style host { symbols: 'h' } @keyframes host { 0% { top: 2px } } @font-face { font-family: f; src: url(h) }");

        var definitions = document.Engine.Definitions;
        Assert.Equal("\"d\"", definitions.FindCounterStyle("both")!.Find(CssDescriptor.Symbols)!.ToString());
        Assert.Equal("\"h\"", definitions.FindCounterStyle("host")!.Find(CssDescriptor.Symbols)!.ToString());
        Assert.NotNull(definitions.FindAnimation("both"));
        Assert.NotNull(definitions.FindAnimation("host"));

        // The last rule for a font is the strongest.
        Assert.Equal(["url(\"h\")", "url(\"d\")"], definitions.Fonts.Select(static rule => rule.Find(CssDescriptor.Src)!.ToString()));

        document.Engine.ChangeUserSheet(null);
        Assert.Null(document.Engine.Definitions.FindCounterStyle("host"));
    }

    [Fact]
    public void ShadowTreeHasItsOwnRules()
    {
        using var document = new StyledDocument(
            "<style>p{color:red}</style><div id=h><template shadowrootmode=open>"
            + "<style>p{width:3px}:host{height:4px}::slotted(b){width:5px}</style><p id=i>x</p><slot></slot></template><b id=s>x</b></div><p id=o>x");
        var root = document.Find("h").ShadowRoot!;
        var inner = document.Engine.GetStyle(root.FindElementById("i")!).Style;

        Assert.Equal("rgb(0, 0, 0)", inner.GetResolvedValue(CssPropertyId.Color).ToString());
        Assert.Equal("3px", inner.GetResolvedValue(CssPropertyId.Width).ToString());
        Assert.Equal("auto", document.GetValue("o", "width"));
        Assert.Equal("4px", document.GetValue("h", "height"));
        Assert.Equal("5px", document.GetValue("s", "width"));
    }

    [Fact]
    public void EqualElementsShareStyle()
    {
        using var document = new StyledDocument("<table><tr><td id=a>x<td id=b>x</table>");

        Assert.Same(document.Engine.GetStyle(document.Find("a")).Style, document.Engine.GetStyle(document.Find("b")).Style);
    }

    [Fact]
    public void ChildSharesInheritedGroups()
    {
        using var document = new StyledDocument("<p id=a style='font-size:20px'><b id=b style='width:3px'>x</b>");

        var outer = document.Engine.GetStyle(document.Document.Body!).Style;
        var inner = document.Engine.GetStyle(document.Find("a")).Style;

        Assert.Same(outer.List, inner.List);
        Assert.NotSame(outer.Font, inner.Font);
    }

    [Fact]
    public void DocumentCanBeCancelled()
    {
        using var document = new StyledDocument("<div id=t></div>");
        using var source = new CancellationTokenSource();
        document.Find("t").Append(Enumerable.Range(0, 1000).Select(_ => new NodeOrText(document.Document.CreateElement("b"))).ToArray());
        source.Cancel();

        Assert.Throws<OperationCanceledException>(() => document.Engine.Update(source.Token));

        // The next update does the work again.
        Assert.Equal(StyleChange.Layout, document.Update());
        Assert.Equal(StyleChange.None, document.Update());
    }

    // Each variable contains the one before twice, so the last one would have a gigabyte.
    [Fact]
    public void ExpandingVariablesHaveLimit()
    {
        var declarations = string.Concat(Enumerable.Range(1, 30).Select(index => $"--a{index}:var(--a{index - 1}) var(--a{index - 1});"));

        using var document = new StyledDocument($"<p id=t style='--a0:x;{declarations}width:3px;height:var(--a30)'>x");

        Assert.Equal("3px", document.GetValue("t", "width"));
        Assert.Equal("auto", document.GetValue("t", "height"));
    }

    [Fact]
    public void LengthOfVariablesIsAnOption()
    {
        const string Html = "<p id=t style='--a:10px 10px;margin:var(--a)'>x";

        using var usual = new StyledDocument(Html);
        using var limited = new StyledDocument(Html, new StyleOptions(maximumVariableLength: 5));

        Assert.Equal("10px", usual.GetValue("t", "margin-left"));
        Assert.Equal("0px", limited.GetValue("t", "margin-left"));
    }

    [Fact]
    public void NumberOfVisitsIsAnOption()
    {
        const string Html = "<style>div:has(b){color:red}</style><div id=t><i></i><i></i><i></i><b></b></div>";

        using var usual = new StyledDocument(Html);
        using var limited = new StyledDocument(Html, new StyleOptions(maximumVisitCount: 2));

        Assert.Equal("rgb(255, 0, 0)", usual.GetValue("t", "color"));
        Assert.Equal("rgb(0, 0, 0)", limited.GetValue("t", "color"));
    }

    [Fact]
    public void DeepDocumentHasStyles()
    {
        using var document = new StyledDocument("<div style='color:red'>" + string.Concat(Enumerable.Repeat("<div>", 400)) + "<b id=t>x");

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    // A single style sheet is missing. The host gets its URI as it is in the document, and the
    // absolute one.
    private static void CheckRequest(StyledDocument document, string uri, string resolvedUri)
    {
        var (key, request) = Assert.Single(document.Engine.ExternalSheets.MissingSheets);
        Assert.Equal(resolvedUri, key);
        Assert.Equal(resolvedUri, request.ResolvedUri);
        Assert.Equal(uri, request.Uri);
    }
}
