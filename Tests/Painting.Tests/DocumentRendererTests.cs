using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Loading;
using HyperText.Painting.Loading;
using HyperText.Painting.Printing;
using HyperText.Painting.Tests.Printing;
using HyperText.Parsing;
using HyperText.Style;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests;

// Layout and drawing for applications that do not display the document
public sealed class DocumentRendererTests
{
    private const string Reset = "<!DOCTYPE html><style>body, p { margin: 0 } body { font: 16px/20px Arial }</style>";

    // Delivers a blue picture with 30 x 10 pixels, a style sheet that refers to another picture,
    // and nothing for all other URIs
    private sealed class FileProvider : ResourceProvider
    {
        public ConcurrentQueue<string> Requests { get; } = [];

        // The URIs as they are in the document and in its style sheets
        public ConcurrentQueue<string> OriginalUris { get; } = [];

        public Action? Loading { get; set; }

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            const int BestQuality = 100;
            Loading?.Invoke();
            Requests.Enqueue(request.ResolvedUri);
            OriginalUris.Enqueue(request.Uri);
            if (request.Kind is ResourceKind.StyleSheet)
            {
                return Task.FromResult<ResourceContent?>(new ResourceContent(Encoding.UTF8.GetBytes("div { height: 50px; background: url(back.png) }")));
            }

            if (!request.ResolvedUri.EndsWith(".png", StringComparison.Ordinal))
            {
                return Task.FromResult<ResourceContent?>(null);
            }

            using var bitmap = new SKBitmap(30, 10);
            bitmap.Erase(SKColors.Blue);
            using var data = bitmap.Encode(SKEncodedImageFormat.Png, BestQuality);
            return Task.FromResult<ResourceContent?>(new ResourceContent(data.ToArray()));
        }
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("<div id=a style='margin: 10px; padding: 5px; width: 100px; height: 50px; border: 1px solid'></div>", "10 10 112 62")]
    // Transformations count, and so do those of elements around this one.
    [InlineData("<div style='width: 200px; transform: translate(10px, 20px)'><div id=a style='height: 100px; transform: rotate(90deg)'></div></div>", "60 -30 100 200")]
    [InlineData("<div style='position: fixed; right: 0; bottom: 0; width: 10px; height: 20px' id=a></div>", "790 580 10 20")]
    [InlineData("<svg style='display: block' width=100 height=100 viewBox='0 0 10 10'><g transform='translate(1 2)'><rect id=a width=3 height=4 /></g></svg>", "10 20 30 40")]
    [InlineData("<table cellspacing=0 cellpadding=0><col><col id=a width=70><tr><td width=30 height=20><td></table>", "30 0 70 20")]
    [InlineData("<div style='height: 30%'></div><div id=a></div>", "0 0 800 0")]
    [InlineData("<div id=a style='display: none'></div>", "")]
    [InlineData("<div id=a style='display: contents'>x</div>", "")]
    public void ElementHasPlace(string content, string expected)
    {
        using var renderer = CreateRenderer(content);
        Assert.Equal(expected, Describe(renderer.FindBounds(FindElement(renderer, "a"))));
    }

    // The density of the screen changes pictures, but not the places in CSS pixels.
    [Fact]
    public void PlacesDoNotDependOnDensity()
    {
        using var renderer = CreateRenderer("<div id=a style='margin: 10px; width: 100px; height: 50px'></div>", new() { PixelRatio = 2 });
        Assert.Equal("10 10 100 50", Describe(renderer.FindBounds(FindElement(renderer, "a"))));
        Assert.Equal(new SizeF(800, 70), renderer.ContentSize);
        Assert.Equal(FindElement(renderer, "a"), renderer.FindElement(new PointF(109, 59)));
        using var picture = SKBitmap.Decode(renderer.CreatePng());
        Assert.Equal(new SKSizeI(1600, 140), picture.Info.Size);
    }

    [Fact]
    public void InlineElementHasRectangleInEachLine()
    {
        using var renderer = CreateRenderer("<p style='width: 40px'>a <b id=a>bb cccc</b></p>");
        var element = FindElement(renderer, "a");
        var rectangles = renderer.FindRectangles(element);
        Assert.Equal(2, rectangles.Length);
        Assert.Equal(20, rectangles[1].Top - rectangles[0].Top);
        Assert.Equal(0, rectangles[1].Left);
        Assert.Equal(RectangleF.Union(rectangles[0], rectangles[1]), renderer.FindBounds(element));
    }

    [Fact]
    public void WordHasPlace()
    {
        using var renderer = CreateRenderer("<p id=a>one two</p><p>x</p>");
        var text = FindElement(renderer, "a").FirstChild!;
        using var range = renderer.Document.CreateRange();
        range.SetStart(text, 0);
        range.SetEnd(text, 4);
        var start = renderer.FindBounds(range)!.Value;
        range.SetStart(text, 4);
        range.SetEnd(text, 7);
        var word = Assert.Single(renderer.FindRectangles(range));
        Assert.Equal(0, start.Left);
        Assert.Equal(start.Right, word.Left, 0.02f);
        Assert.InRange(word.Width, 20, 40);

        // The whole document has the box of each element that is directly in it, and all texts.
        range.SelectContents(renderer.Document.Body!);
        Assert.Equal(4, renderer.FindRectangles(range).Length);
        range.Collapse(true);
        Assert.Null(renderer.FindBounds(range));

        using var otherRange = new HtmlParser(new HtmlParserOptions()).ParseDocument("x", Token).Document.CreateRange();
        Assert.Throws<ArgumentException>(() => renderer.FindBounds(otherRange));
    }

    [Fact]
    public void LayoutFollowsDocument()
    {
        using var renderer = CreateRenderer("<div id=a style='height: 10px'></div><p id=b>x</p><input id=c type=checkbox><style>#c:checked { height: 90px }</style>");
        var first = FindElement(renderer, "a");
        var second = FindElement(renderer, "b");
        Assert.Equal(10, renderer.FindBounds(second)!.Value.Top);
        first.SetAttribute("style", "height: 30px");
        Assert.Equal(30, renderer.FindBounds(second)!.Value.Top);
        second.TextContent = "x\nx";
        second.SetAttribute("style", "white-space: pre");
        Assert.Equal(40, renderer.FindBounds(second)!.Value.Height);
        ((InputElement)FindElement(renderer, "c")).IsChecked = true;
        Assert.Equal(90, renderer.FindBounds(FindElement(renderer, "c"))!.Value.Height);
        first.Remove();
        Assert.Null(renderer.FindBounds(first));
        Assert.Equal(0, renderer.FindBounds(second)!.Value.Top);
    }

    [Fact]
    public void PointFindsElement()
    {
        using var renderer = CreateRenderer("<div id=a style='height: 50px'><b id=b>text</b></div>");
        Assert.Equal("b", renderer.FindElement(new PointF(5, 5))?.GetAttribute("id"));
        Assert.Equal("a", renderer.FindElement(new PointF(500, 40))?.GetAttribute("id"));
        Assert.Equal(renderer.Document.DocumentElement, renderer.FindElement(new PointF(500, 599)));
        Assert.Null(renderer.FindElement(new PointF(500, 600)));
        Assert.Null(renderer.FindElement(new PointF(-1, 5)));
        Assert.Null(renderer.FindElement(new PointF(800, 5)));
    }

    [Fact]
    public void ValuesUseTheLayout()
    {
        const string Content = "<style>#a { container-type: inline-size; width: 300px } @container (width < 400px) { p { color: red } }</style><div id=a><p id=b>x</p></div>";
        using var renderer = CreateRenderer(Content);
        Assert.Equal("rgb(255, 0, 0)", renderer.GetValue(FindElement(renderer, "b"), "color"));
        FindElement(renderer, "a").SetAttribute("style", "width: 500px");
        Assert.Equal("rgb(0, 0, 0)", renderer.GetValue(FindElement(renderer, "b"), "color"));
        Assert.Null(renderer.FindPartValue(FindElement(renderer, "b"), "::before", "color"));
    }

    [Fact]
    public void DocumentBecomesPicture()
    {
        using var renderer = CreateRenderer("<div style='width: 900px; height: 700px; background: #f00'></div><div id=a style='height: 9.5px; background: #00f'></div>");
        using var picture = SKBitmap.Decode(renderer.CreatePng());
        Assert.Equal(new SKSizeI(900, 710), picture.Info.Size);
        Assert.Equal(SKColors.Red, picture.GetPixel(899, 699));
        Assert.Equal(SKColors.Blue, picture.GetPixel(0, 700));
        Assert.Equal(SKColors.White, picture.GetPixel(850, 705));

        using var element = SKBitmap.Decode(renderer.CreatePng(renderer.FindBounds(FindElement(renderer, "a"))!.Value));
        Assert.Equal(new SKSizeI(800, 10), element.Info.Size);
        Assert.Equal(SKColors.Blue, element.GetPixel(799, 8));
        Assert.Throws<ArgumentOutOfRangeException>(() => renderer.CreatePng(new RectangleF(5, 5, 0, 10)));
    }

    [Fact]
    public void BackgroundCanBeTransparent()
    {
        using var renderer = CreateRenderer("<div style='width: 50px; height: 20px; background: #0f08'></div>", new() { Background = Color.Transparent });
        using var picture = SKBitmap.Decode(renderer.CreatePng());
        Assert.Equal(new SKColor(0, 255, 0, 0x88), picture.GetPixel(10, 10));
        Assert.Equal(0, picture.GetPixel(60, 10).Alpha);
    }

    // By default, a document with a dark design is on a dark color.
    [Theory]
    [InlineData("", 0xFFFFFFFF)]
    [InlineData("<style>html { color-scheme: dark }</style>", 0xFF121212)]
    public void BackgroundDependsOnDesign(string content, uint expected)
    {
        using var renderer = CreateRenderer(content + "<p>x</p>");
        using var picture = SKBitmap.Decode(renderer.CreatePng());
        Assert.Equal((SKColor)expected, picture.GetPixel(700, 5));
        using var outside = SKBitmap.Decode(renderer.CreatePng(new RectangleF(799, 0, 2, 1)));
        Assert.Equal((SKColor)expected, outside.GetPixel(0, 0));
        Assert.Equal(0, outside.GetPixel(1, 0).Alpha);
    }

    [Fact]
    public void ApplicationSuppliesMemory()
    {
        using var renderer = CreateRenderer("<div style='margin: 10px; width: 10px; height: 10px; background: #f00'></div>");
        var pixels = new byte[4 * 2 * 4];
        var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            renderer.Draw(new Rectangle(18, 18, 4, 2), handle.AddrOfPinnedObject(), 4 * 4);
            Assert.Throws<ArgumentOutOfRangeException>(() => renderer.Draw(new Rectangle(18, 18, 4, 2), handle.AddrOfPinnedObject(), 4));
        }
        finally
        {
            handle.Free();
        }

        // Blue, green, red and alpha
        Assert.Equal([0, 0, 255, 255, 0, 0, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255], pixels[..16]);
    }

    [Fact]
    public void LargePicturesHaveLimit()
    {
        using var renderer = CreateRenderer("<div style='height: 1000000000px'></div>", limits: new RenderingLimits(maximumImagePixelCount: 80_000));
        using var picture = SKBitmap.Decode(renderer.CreatePng());
        Assert.Equal(new SKSizeI(800, 100), picture.Info.Size);
        Assert.Throws<ArgumentOutOfRangeException>(() => renderer.CreatePng(new RectangleF(0, 0, 800, 101)));
    }

    [Fact]
    public async Task ApplicationLoadsFiles()
    {
        const string Content = "<link rel=stylesheet href=style.css><img id=a src=a.png style='display: block'><div></div><img id=b src=missing.gif alt='' style='display: block'>";
        using var renderer = CreateRenderer(Content);
        var image = FindElement(renderer, "a");
        Assert.NotEqual("0 0 30 10", Describe(renderer.FindBounds(image)));

        var provider = new FileProvider();
        provider.Loading = () => Assert.Throws<InvalidOperationException>(() => renderer.FindBounds(image));
        Assert.Equal(LoadOutcome.Complete, await renderer.LoadResources(provider, Token));
        Assert.Equal(["https://a.example/a.png", "https://a.example/back.png", "https://a.example/missing.gif", "https://a.example/style.css"], provider.Requests.Order());
        Assert.Contains("a.png", provider.OriginalUris);
        Assert.Contains("style.css", provider.OriginalUris);
        Assert.Equal("0 0 30 10", Describe(renderer.FindBounds(image)));
        using var picture = SKBitmap.Decode(renderer.CreatePng());
        Assert.Equal(SKColors.Blue, picture.GetPixel(10, 40));

        // A second call only requests what is new or was missing.
        provider.Requests.Clear();
        image.SetAttribute("src", "b.png");
        Assert.Equal(LoadOutcome.Complete, await renderer.LoadResources(provider, Token));
        Assert.Equal(["https://a.example/b.png", "https://a.example/missing.gif"], provider.Requests.Order());
    }

    // An application can load everything again, for example when the network is back.
    [Fact]
    public async Task MissingStyleSheetCanArriveLater()
    {
        using var renderer = CreateRenderer("<link rel=stylesheet href=style.css><div id=a></div>");
        var provider = new FileProvider { Loading = static () => throw new IOException("The network is missing.") };
        await renderer.LoadResources(provider, Token);
        Assert.Equal("0 0 800 0", Describe(renderer.FindBounds(FindElement(renderer, "a"))));
        Assert.Empty(provider.Requests);

        provider.Loading = null;
        await renderer.LoadResources(provider, Token);
        Assert.Equal("0 0 800 50", Describe(renderer.FindBounds(FindElement(renderer, "a"))));
        Assert.Equal(["https://a.example/back.png", "https://a.example/style.css"], provider.Requests.Order());
    }

    [Fact]
    public async Task LoadingCanEndEarly()
    {
        const string Content = "<img src=a.png>";
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        using var renderer = CreateRenderer(Content);
        Assert.Equal(LoadOutcome.Canceled, await renderer.LoadResources(new FileProvider(), source.Token));
        Assert.Throws<OperationCanceledException>(() => renderer.Update(source.Token));

        // The document stays usable.
        Assert.Equal(new SizeF(800, 20), renderer.ContentSize);
        using var slowRenderer = CreateRenderer(string.Concat(Enumerable.Repeat("<p>text</p>", 5000)), limits: new RenderingLimits(maximumLoadTime: TimeSpan.FromMilliseconds(1)));
        Assert.Equal(LoadOutcome.TimedOut, await slowRenderer.LoadResources(new FileProvider(), Token));
    }

    [Fact]
    public void OptionsCanChange()
    {
        const string Content = "<style>div { height: 10px; background: #fff } @media (width < 500px) { div { height: 20px } }</style><div id=a></div>";
        var options = new DocumentRenderOptions();
        using var renderer = CreateRenderer(Content, options);
        var element = FindElement(renderer, "a");

        // Changes of the object itself do not have an effect.
        options.Width = 400;
        Assert.Equal("0 0 800 10", Describe(renderer.FindBounds(element)));
        options.UseDarkColors = true;
        options.UnsupportedDarkMode = UnsupportedDarkMode.Recolor;
        options.DarkBackground = Color.FromArgb(16, 32, 48);
        options.UserStyleSheet = "div { margin: 5px }";
        options.DefaultFontFamily = "Arial";
        renderer.ChangeOptions(options);
        Assert.Equal("5 5 390 20", Describe(renderer.FindBounds(element)));
        using var picture = SKBitmap.Decode(renderer.CreatePng(new RectangleF(10, 10, 1, 1)));
        Assert.Equal(new SKColor(16, 32, 48), picture.GetPixel(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => renderer.ChangeOptions(new DocumentRenderOptions { PixelRatio = 0 }));
    }

    // The pages use the files that are there already, and the document itself stays the same.
    [Fact]
    public async Task DocumentHasPages()
    {
        using var renderer = CreateRenderer("<img src=a.png style='display: block'><p style='height: 100px; background: #f00'></p>");
        var provider = new FileProvider();
        await renderer.LoadResources(provider, Token);
        var options = new PrintOptions { PaperSize = new PaperSize(100, 100), Margins = new PageMargins(0), PrintBackgrounds = true };
        var pages = await renderer.Paginate(options, Token);
        Assert.Equal(2, pages.PageSizes.Length);
        Assert.Equal("blue red", PagePixels.DescribeColumn(pages, 0, 10));
        Assert.Equal("red white", PagePixels.DescribeColumn(pages, 1, 10));
        Assert.Single(provider.Requests);
        Assert.Equal(new SizeF(800, 110), renderer.ContentSize);
        using var stream = new MemoryStream();
        pages.WritePdf(stream, cancellationToken: Token);
        Assert.StartsWith("%PDF-", Encoding.Latin1.GetString(stream.ToArray()));
    }

    [Fact]
    public void DocumentHasSingleUser()
    {
        var document = ParseDocument("x");
        using (new DocumentRenderer(document))
        {
            Assert.Throws<InvalidOperationException>(() => new DocumentRenderer(document));
            Assert.Throws<InvalidOperationException>(() => new DocumentStyles(document));
        }

        var renderer = new DocumentRenderer(document);
        renderer.Dispose();
        renderer.Dispose();
        Assert.Throws<ObjectDisposedException>(() => renderer.ContentSize);
        using var styles = new DocumentStyles(document);
        Assert.Equal("block", styles.GetValue(document.Body!, "display"));
    }

    [Fact]
    public void DocumentsCanHaveThreads()
    {
        var results = new ConcurrentBag<string>();
        Parallel.For(0, 20, i =>
        {
            using var renderer = CreateRenderer($"<p style='font: {10 + i}px Arial'>some text</p><p id=a>x</p>");
            using var picture = SKBitmap.Decode(renderer.CreatePng());
            results.Add($"{i} {picture.Height == (int)Math.Ceiling(renderer.ContentSize.Height)}");
        });
        Assert.Equal(20, results.Count(static result => result.EndsWith("True", StringComparison.Ordinal)));
    }

    // The place and the picture already contain a change of a rule, in the document as well as in a
    // file.
    [Fact]
    public async Task RuleChangesPlace()
    {
        using var renderer = CreateRenderer("<link rel=stylesheet href=style.css><style>#a { width: 10px; height: 10px }</style><div id=a></div>");
        await renderer.LoadResources(new FileProvider(), Token);
        var element = FindElement(renderer, "a");
        Assert.Equal("0 0 10 10", Describe(renderer.FindBounds(element)));
        var styleSheets = renderer.FindStyleSheets();
        Assert.Equal(["style", "link", "style"], styleSheets.Select(static styleSheet => styleSheet.OwnerElement!.Name.LocalName));
        Assert.Equal("https://a.example/style.css", styleSheets[1].Uri);
        Assert.True(styleSheets[2].Rules[0].Style!.SetValue("width", "20px"));
        Assert.Equal("0 0 20 10", Describe(renderer.FindBounds(element)));
        Assert.NotNull(styleSheets[1].AddRule("#a { margin-left: 5px }"));
        Assert.Equal("5 0 20 10", Describe(renderer.FindBounds(element)));
        Assert.True(styleSheets[2].RemoveRule(styleSheets[2].Rules[0]));

        // The height is from the file.
        Assert.Equal("5 0 795 50", Describe(renderer.FindBounds(element)));
    }

    private static DocumentRenderer CreateRenderer(string content, DocumentRenderOptions? options = null, RenderingLimits? limits = null)
    {
        return new DocumentRenderer(ParseDocument(content), options, limits);
    }

    private static Document ParseDocument(string content)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(Reset + content, Token).Document;
        document.Uri = "https://a.example/";
        return document;
    }

    private static Element FindElement(DocumentRenderer renderer, string id)
    {
        return renderer.Document.FindElementById(id)!;
    }

    private static string Describe(RectangleF? rectangle)
    {
        return rectangle is { } place
            ? FormattableString.Invariant($"{place.X:0.##} {place.Y:0.##} {place.Width:0.##} {place.Height:0.##}")
            : "";
    }
}
