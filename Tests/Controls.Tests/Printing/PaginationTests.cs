using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using SkiaSharp;
using Std.Html.Controls.Editor;
using Std.Html.Controls.Html;
using Std.Html.Controls.Printing;
using Std.Html.Controls.Resources;
using Std.Html.Controls.Tests.Viewer;
using Xunit;

namespace Std.Html.Controls.Tests.Printing;

public sealed class PaginationTests
{
    private const string Reset = "<!DOCTYPE html><style>body, p { margin: 0 } p { print-color-adjust: exact }</style>";
    private const string Red = "<p style='height: 60px; background: #f00'></p>";
    private const string Blue = "<p style='height: 60px; background: #00f'></p>";

    // Delivers a picture with one color for each address, and remembers the requests.
    private sealed class PictureProvider : ResourceProvider
    {
        public ConcurrentQueue<string> Requests { get; } = [];

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            Requests.Enqueue(request.Text);
            if (request.Kind is ResourceKind.StyleSheet)
            {
                return Task.FromResult<ResourceContent?>(new ResourceContent(Encoding.UTF8.GetBytes("div { height: 30px; background: url(cid:late); print-color-adjust: exact }")));
            }

            if (request.Text.Contains("later", StringComparison.Ordinal))
            {
                return Task.FromResult<ResourceContent?>(ResourceContent.NotDownloaded);
            }

            var content = request.Text.Contains("missing", StringComparison.Ordinal)
                ? null
                : new ResourceContent(CreatePicture(SKColors.Blue));
            return Task.FromResult(content);
        }
    }

    [Fact]
    public async Task OptionsChangeThePaper()
    {
        var a4 = await PaginatedDocument.Create(new PrintableDocument("x"), new PrintOptions { PaperSize = PaperSize.A4 }, Token);
        var landscape = await PaginatedDocument.Create(new PrintableDocument("x"), new PrintOptions { PaperSize = PaperSize.Letter, IsLandscape = true }, Token);
        var css = await PaginatedDocument.Create(new PrintableDocument("<style>@page { size: 200px 100px } body { margin: 0 }</style>x"), new PrintOptions { UseCssPageSize = true }, Token);
        Assert.Equal(LoadOutcome.Complete, a4.Outcome);
        var size = Assert.Single(a4.PageSizes);
        Assert.Equal(793.7, size.Width, 0.1);
        Assert.Equal(1122.5, size.Height, 0.1);
        Assert.Equal(new Size(1056, 816), Assert.Single(landscape.PageSizes));
        Assert.Equal(new Size(200, 100), Assert.Single(css.PageSizes));
    }

    [Theory]
    [InlineData(null, "white red blue | white blue white")]
    // The margins of the application win over those of the message.
    [InlineData("0", "red blue | blue white")]
    [InlineData("0 20", "white red white | white blue white")]
    public async Task MessageHasPages(string? margins, string expected)
    {
        var options = CreateOptions();
        options.Margins = margins is null
            ? null
            : Thickness.Parse(margins);
        var document = await PaginatedDocument.Create(new PrintableDocument($"{Reset}<style>@page {{ margin: 10px 0 0 }}</style>{Red}{Blue}"), options, Token);
        Assert.Equal(expected, Describe(document));
    }

    [Fact]
    public async Task BackgroundsNeedAnOption()
    {
        const string Markup = "<!DOCTYPE html><style>body { margin: 0 }</style><div style='height: 20px; background: #f00'></div>";
        var options = CreateOptions();
        Assert.Equal("white", Describe(await PaginatedDocument.Create(new PrintableDocument(Markup), options, Token)));
        options.PrintBackgrounds = true;
        Assert.Equal("red white", Describe(await PaginatedDocument.Create(new PrintableDocument(Markup), options, Token)));
    }

    [Theory]
    [InlineData(Red + Blue, "lime red blue | blue white")]
    // What does not fit below the header moves to the next page like after every other block.
    [InlineData("<p style='height: 90px; background: #f00; break-inside: avoid'></p>", "lime white | red white")]
    // The old document fills the rest of the page, but not another one.
    [InlineData("<!--quirks--><body bgcolor=red>", "lime red")]
    [InlineData("<style>html, body { height: 100% } body { print-color-adjust: exact; background: #f00 }</style>", "lime red")]
    // The name of the page does not separate the message from the header.
    [InlineData("<style>@page x { margin: 0 } p { page: x }</style>" + Red, "lime red white")]
    // The styles of the message do not have an effect on the header.
    [InlineData("<style>p { background: #00f !important }</style>" + Red, "lime blue white")]
    public async Task HeaderIsAboveTheMessage(string markup, string expected)
    {
        var options = CreateOptions();
        options.PrintBackgrounds = true;
        options.Header = "<style>body { margin: 0 } p { margin: 0; height: 20px; background: #0f0 }</style><p></p>";
        var isOld = markup.StartsWith("<!--quirks-->", StringComparison.Ordinal);
        var source = isOld
            ? markup.Replace("<!--quirks-->", "", StringComparison.Ordinal)
            : Reset + markup;
        Assert.Equal(expected, Describe(await PaginatedDocument.Create(new PrintableDocument(source), options, Token)));
    }

    [Fact]
    public async Task HeaderCanBeLongerThanAPage()
    {
        var options = CreateOptions();
        options.PrintBackgrounds = true;
        options.Header = "<style>body { margin: 0 }</style><div style='height: 130px; background: #0f0'></div>";
        Assert.Equal("lime | lime red white", Describe(await PaginatedDocument.Create(new PrintableDocument(Reset + Red), options, Token)));
    }

    // The edges of the header are between two pixels in most resolutions, and a trace of the other color would remain there.
    [Fact]
    public async Task BackgroundStartsBelowTheHeader()
    {
        const double DotsPerInch = 79.3;
        const int Margin = 10;
        const int HeaderHeight = 20;
        const double Scale = DotsPerInch / 96;
        var options = CreateOptions();
        options.PrintBackgrounds = true;
        options.Margins = new Thickness(Margin);
        options.Header = $"<style>body {{ margin: 0 }}</style><div style='height: {HeaderHeight}px'></div>";
        const string Markup = "<style>html { background: #00f }</style><p style='height: 30px; background: #f00'></p>";
        var document = await PaginatedDocument.Create(new PrintableDocument(Reset + Markup), options, Token);
        var end = (int)((Margin + HeaderHeight) * Scale);
        Assert.All(Enumerable.Range(0, end), row => Assert.Equal(Colors.White, PagePixels.FindColor(document, 0, new PixelPoint(20, row), DotsPerInch)));
        Assert.Equal(Colors.Red, PagePixels.FindColor(document, 0, new PixelPoint(20, end + 2), DotsPerInch));

        // The background continues below the content.
        Assert.Equal(Colors.Blue, PagePixels.FindColor(document, 0, new PixelPoint(20, end + (int)(40 * Scale)), DotsPerInch));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task MarginsHaveContent(bool isFromApplication, bool hasFixedMargins)
    {
        const string Rule = "@page { margin: 20px; @top-center { content: ''; background: #ff0 } }";
        var options = CreateOptions();
        options.PrintBackgrounds = true;
        options.Margins = hasFixedMargins
            ? new Thickness(20)
            : null;
        options.StyleSheet = isFromApplication
            ? Rule
            : null;
        var markup = isFromApplication
            ? Reset
            : $"{Reset}<style>{Rule}</style>";
        var document = new PrintableDocument(markup + "<p style='height: 30px; background: #f00'></p>");
        Assert.Equal("yellow red white", Describe(await PaginatedDocument.Create(document, options, Token)));
    }

    [Fact]
    public async Task PageNumbersNeedAnOption()
    {
        var options = CreateOptions();
        options.Margins = new Thickness(20);
        options.ShowPageNumbers = true;
        var document = await PaginatedDocument.Create(new PrintableDocument("<!DOCTYPE html>"), options, Token);
        var pixels = Enumerable.Range(30, 40).SelectMany(static x => Enumerable.Range(80, 20).Select(y => new PixelPoint(x, y)));
        Assert.Contains(pixels, point => PagePixels.FindColor(document, 0, point) != Colors.White);
    }

    [Fact]
    public async Task HostDeliversFiles()
    {
        var provider = new PictureProvider();
        var document = new PrintableDocument($"{Reset}<link rel=stylesheet href='cid:style'><img src='cid:first' style='display: block; width: 100px; height: 20px'><div></div><img src='cid:missing'>")
        {
            ResourceProvider = provider,
        };
        var pages = await PaginatedDocument.Create(document, CreateOptions(), Token);
        Assert.Equal("blue white", Describe(pages));
        Assert.Equal(["cid:first", "cid:late", "cid:missing", "cid:style"], provider.Requests.Order());
    }

    // An image that is not downloaded has its place on paper too. If it looks broken instead, its text only needs a single line.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PlaceholdersArePrinted(bool hasPlaceholders)
    {
        var document = new PrintableDocument($"{Reset}<img src='cid:later' width=100 height=60 alt='text' style='vertical-align: top'>{Blue}")
        {
            ResourceProvider = new PictureProvider(),
            ShowImagePlaceholders = hasPlaceholders,
        };
        var pages = await PaginatedDocument.Create(document, CreateOptions(), Token);
        var textEnd = PagePixels.FindColor(pages, 0, new PixelPoint(50, 40));
        Assert.Equal(!hasPlaceholders, textEnd == Colors.Blue);
        Assert.Equal(Colors.Blue, PagePixels.FindColor(pages, 0, new PixelPoint(50, 70)));
        Assert.Equal(hasPlaceholders, PagePixels.FindColor(pages, 0, new PixelPoint(50, 0)) != Colors.White);
    }

    [Fact]
    public async Task LimitsApply()
    {
        const string LongMessage = "<!DOCTYPE html><p style='height: 1000000px'>x";
        var limited = new PrintableDocument(LongMessage) { Limits = new HtmlLimits(maximumPageCount: 7) };
        var pages = await PaginatedDocument.Create(limited, CreateOptions(), Token);
        Assert.Equal(LoadOutcome.Incomplete, pages.Outcome);
        Assert.Equal(7, pages.PageSizes.Length);

        var slow = new PrintableDocument(LongMessage) { Limits = new HtmlLimits(maximumLoadTime: TimeSpan.FromMilliseconds(1)) };
        pages = await PaginatedDocument.Create(slow, CreateOptions(), Token);
        Assert.Equal(LoadOutcome.TimedOut, pages.Outcome);
        Assert.Empty(pages.PageSizes);

        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        pages = await PaginatedDocument.Create(new PrintableDocument(LongMessage), CreateOptions(), source.Token);
        Assert.Equal(LoadOutcome.Canceled, pages.Outcome);
    }

    [Fact]
    public async Task PdfFileHasDetailsAndSelectedPages()
    {
        var document = await PaginatedDocument.Create(new PrintableDocument(Reset + Red + Blue + Red + Blue), CreateOptions(), Token);
        using var stream = new MemoryStream();
        document.WritePdf(stream, new PdfDetails { Title = "Offer" }, [2, 0], Token);
        var text = Encoding.Latin1.GetString(stream.ToArray());
        Assert.Equal(3, document.PageSizes.Length);
        Assert.Contains("/Count 2", text);
        Assert.Contains("Offer", text);
    }

    [Fact]
    public async Task PagesCanBeDrawnInAnyResolution()
    {
        var document = await PaginatedDocument.Create(new PrintableDocument(Reset + Red + Blue), CreateOptions(), Token);
        Assert.Equal(Colors.Red, PagePixels.FindColor(document, 0, new PixelPoint(10, 59)));
        Assert.Equal(Colors.Blue, PagePixels.FindColor(document, 0, new PixelPoint(10, 60)));
        Assert.Equal(Colors.Red, PagePixels.FindColor(document, 0, new PixelPoint(999, 599), 960));
        Assert.Equal(Colors.Blue, PagePixels.FindColor(document, 0, new PixelPoint(999, 600), 960));
    }

    [Fact]
    public Task ViewerPrintsWhatItDisplays()
    {
        return ViewerWindow.Run("", async window =>
        {
            var viewer = window.Viewer;
            var provider = new PictureProvider();
            viewer.ResourceProvider = provider;
            await viewer.Load($"{Reset}<img src='cid:first' style='display: block; width: 100px; height: 20px'>{Red}");
            await window.WaitForFiles();
            Assert.Single(provider.Requests);
            var document = viewer.Document;
            Assert.Equal("blue red white", Describe(await viewer.Paginate(CreateOptions(), Token)));
            Assert.Single(provider.Requests);
            Assert.Same(document, viewer.Document);
            viewer.Clear();
            Assert.Empty((await viewer.Paginate(CreateOptions(), Token)).PageSizes);
        });
    }

    // In the first encoding, Hebrew letters already have the order of the screen, so the first one is on the left. It has a red background here.
    [Theory]
    [InlineData("iso-8859-8", true)]
    [InlineData("iso-8859-8-i", false)]
    public Task PagesKeepTheOrderOfHebrewLetters(string charset, bool isFirstOnTheLeft)
    {
        return ViewerWindow.Run("", async window =>
        {
            const string Letters = "<div style='font: 40px/40px Arial'><b style='background: #f00'>\u00E0</b><b style='background: #00f'>\u00E1</b></div>";
            const int ScreenResolution = 96;
            var viewer = window.Viewer;
            await viewer.Load(Encoding.Latin1.GetBytes(Reset + Letters), charset);
            var options = CreateOptions();
            options.PrintBackgrounds = true;
            var color = PagePixels.FindColor(await viewer.Paginate(options, Token), 0, new PixelPoint(1, 1), ScreenResolution);
            var expected = isFirstOnTheLeft
                ? Colors.Red
                : Colors.Blue;
            Assert.Equal(expected, color);
            Assert.Equal(expected, window.FindPixel(1, 1));
        });
    }

    [Theory]
    // Only the paragraphs between the marks remain, together with the elements around them.
    [InlineData("<p>a</p><p id=s style='height: 30px; background: #f00'>b</p><p id=e style='height: 20px; background: #00f'>c</p><p>d</p>", "red blue white")]
    [InlineData("<div style='border-top: 10px solid #0f0'><p>a</p><p id=s style='height: 30px; background: #f00'>b</p><p id=e style='height: 20px; background: #00f'>c</p></div><p>d</p>", "lime red blue white")]
    public Task SelectionIsEnough(string markup, string expected)
    {
        return ViewerWindow.Run("", async window =>
        {
            var viewer = window.Viewer;
            await viewer.Load($"{Reset}<style>p {{ font-size: 1px }}</style>{markup}");
            var document = viewer.Document!;
            var selection = document.Selection;
            var options = CreateOptions();
            options.SelectionOnly = true;
            Assert.Contains("white", Describe(await viewer.Paginate(options, Token)));
            selection.SetBaseAndExtent(document.FindElementById("s")!.FirstChild!, 0, document.FindElementById("e")!.FirstChild!, 1);
            Assert.Equal(expected, Describe(await viewer.Paginate(options, Token)));
            Assert.NotNull(document.FindElementById("s")!.PreviousSibling);
        });
    }

    [Fact]
    public Task EditorPrintsTheDraft()
    {
        return TestApplication.Run(async () =>
        {
            var editor = new HtmlEditor();
            await editor.Load(Reset + Red);

            // The body of a draft keeps its usual margin.
            Assert.Equal("white red white", Describe(await editor.Paginate(CreateOptions(), Token)));
        });
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static PrintOptions CreateOptions()
    {
        return new PrintOptions { PaperSize = new PaperSize(100, 100), Margins = default(Thickness) };
    }

    private static string Describe(PaginatedDocument document)
    {
        return string.Join(" | ", Enumerable.Range(0, document.PageSizes.Length).Select(page => PagePixels.DescribeColumn(document, page, 50)));
    }

    private static byte[] CreatePicture(SKColor color)
    {
        const int BestQuality = 100;
        using var bitmap = new SKBitmap(1, 1);
        bitmap.SetPixel(0, 0, color);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, BestQuality);
        return data.ToArray();
    }
}
