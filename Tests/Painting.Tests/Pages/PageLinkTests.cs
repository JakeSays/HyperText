using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HyperText.Fonts;
using HyperText.Fonts.Glyphs;
using HyperText.Layout.Pagination;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Painting.Skia;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// Links and text in PDF files
public sealed class PageLinkTests
{
    private const int PageSize = 100;

    [Theory]
    [InlineData("<a href='https://example.com/a?b=ü' style='display: block; height: 20px'></a>", "https://example.com/a?b=%C3%BC 0,0 100,20")]
    [InlineData("<a href='#news' style='display: block; height: 20px'></a>", "#news 0,0 100,20")]
    [InlineData("<a href='mailto:a@example.com'><img width=30 height=40 style='vertical-align: top'></a>", "mailto:a@example.com 0,0 30,40")]
    [InlineData("<a href='http://a/' style='display: block; height: 120px'></a>", "http://a/ 0,0 100,100 | http://a/ 0,0 100,20")]
    [InlineData("<a style='display: block; height: 20px'></a>", "")]
    [InlineData("<a href='javascript:a()' style='display: block; height: 20px'></a>", "")]
    [InlineData("<a href='http://a/' style='display: block; height: 20px; visibility: hidden'></a>", "")]
    // A part of an image can also be a link.
    [InlineData("<img usemap='#m' width=60 height=40 style='display: block'><map name=m><area shape=rect coords='10,10,30,90' href='http://a/'></map>", "http://a/ 10,10 30,40")]
    [InlineData("<svg width=50 height=50 style='display: block'><a href='http://a/'><rect x=10 y=10 width=20 height=20 /></a></svg>", "http://a/ 10,10 30,30")]
    public void LinksHaveAreas(string html, string expected)
    {
        var pages = Print(html).Select(static page => string.Join(" ", page.DisplayList.Steps.OfType<LinkStep>().Select(Describe)));
        Assert.Equal(expected, string.Join(" | ", pages));
    }

    [Fact]
    public void EachLineOfALinkIsAnArea()
    {
        const string Html = "<p style='font: 20px/30px sans-serif'><a href='http://a/'>one two three four five six</a></p>";
        var links = Print(Html).SelectMany(static page => page.DisplayList.Steps.OfType<LinkStep>()).ToList();
        Assert.True(links.Count >= 3);
        Assert.All(links, static link => Assert.True(link.Area.Height < 30));
    }

    [Theory]
    [InlineData("<h1 id=x style='position: relative; left: 10px; width: 50px; height: 20px'></h1>", "x 10,50")]
    // An empty element does not have a place of its own, so the next one counts.
    [InlineData("<a name=x></a><p style='height: 20px'></p>", "x 0,50")]
    [InlineData("<p style='height: 70px'></p><h1 id=x style='height: 20px'></h1>", " | x 0,20")]
    [InlineData("<h1 id=y></h1>", "")]
    public void PagesKnowTheTargetsOfLinks(string html, string expected)
    {
        var pages = Print($"<a href='#x' style='display: block; height: 50px'></a>{html}")
            .Select(static page => string.Join(" ", page.LinkTargets.Select(target => string.Create(CultureInfo.InvariantCulture, $"{target.Name} {target.Point.X},{target.Point.Y}"))));
        Assert.Equal(expected, string.Join(" | ", pages));
    }

    [Fact]
    public void PdfFileContainsLinks()
    {
        const string Html = "<a href='https://example.com/' style='display: block; height: 20px'></a><a href='#x' style='display: block; height: 20px'></a><p id=x>x</p>";
        using var stream = new MemoryStream();
        PdfWriter.Write(stream, Print(Html), cancellationToken: TestContext.Current.CancellationToken);
        var text = Encoding.Latin1.GetString(stream.ToArray());
        Assert.Contains("/URI (https://example.com/)", text);
        Assert.Contains("/Dest /x", text);
        Assert.Contains("/Dests", text);
    }

    // The characters that lack a glyph of their own belong to the one before them, but those that
    // nobody can see are missing.
    [Theory]
    [InlineData("abc", false, "abc")]
    [InlineData("añ😀b", false, "añ😀b")]
    [InlineData("a\u200Bb", false, null)]
    [InlineData("אבג", true, "אבג")]
    public void GlyphsKnowTheirCharacters(string text, bool isRightToLeft, string? expected)
    {
        var fonts = new SkiaFontProvider(keepsText: true);
        var shape = fonts.Shape(text, 0, text.Length, ComputedStyle.Initial, isRightToLeft);
        var parts = shape.Parts.Select(part => GlyphCharacters.Create(shape, part)!);
        if (isRightToLeft)
        {
            parts = parts.Reverse();
        }

        var characters = string.Concat(parts.Select(static part => Encoding.UTF8.GetString(part.Bytes)));
        if (expected is null)
        {
            // It depends on the font whether the invisible space has a glyph.
            Assert.Contains(characters, new[] { "ab", text });
        }
        else
        {
            Assert.Equal(expected, characters);
        }
    }

    [Fact]
    public void ScreenDoesNotKeepTheText()
    {
        var shape = new SkiaFontProvider().Shape("abc", 0, 3, ComputedStyle.Initial, false);
        Assert.Null(GlyphCharacters.Create(shape, shape.Parts[0]));
    }

    private static string Describe(LinkStep link)
    {
        var area = link.Area;
        var mark = link.IsInner
            ? "#"
            : "";
        return string.Create(CultureInfo.InvariantCulture, $"{mark}{link.Uri} {area.Left},{area.Top} {area.Right},{area.Bottom}");
    }

    private static ImmutableArray<PrintedPage> Print(string html)
    {
        const string StyleSheet = "<style>body, h1, p { margin: 0 }</style>";
        var cancellationToken = TestContext.Current.CancellationToken;
        var document = new HtmlParser(new HtmlParserOptions())
            .ParseDocument("<!DOCTYPE html>" + StyleSheet + html, cancellationToken)
            .Document;
        document.Uri = "about:blank";
        var settings = new PaperSettings(new PageDefaults(PageSize, PageSize, 0, 0, 0, 0, false));
        var environment = new StyleEnvironment(DocumentPaginator.CreateMedia(settings), fonts: PageRenderer.CreateMeasurer());
        using var renderer = new PageRenderer(document, environment);
        return renderer.RenderPages(settings, true, out _, cancellationToken);
    }
}
