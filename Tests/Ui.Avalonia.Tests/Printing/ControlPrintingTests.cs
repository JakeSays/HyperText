using System.Collections.Concurrent;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Layout.Loading;
using HyperText.Painting.Loading;
using HyperText.Painting.Printing;
using HyperText.Painting.Tests.Printing;
using HyperText.Ui.Avalonia.Editor;
using HyperText.Ui.Avalonia.Tests.Viewer;
using SkiaSharp;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Printing;

// Printing what a control displays
public sealed class ControlPrintingTests
{
    private const string Reset = "<!DOCTYPE html><style>body, p { margin: 0 } p { print-color-adjust: exact }</style>";
    private const string Red = "<p style='height: 60px; background: #f00'></p>";

    // Delivers a blue picture for each URI, and remembers the requests.
    private sealed class PictureProvider : ResourceProvider
    {
        public ConcurrentQueue<string> Requests { get; } = [];

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            const int BestQuality = 100;
            Requests.Enqueue(request.Uri);
            using var bitmap = new SKBitmap(1, 1);
            bitmap.SetPixel(0, 0, SKColors.Blue);
            using var data = bitmap.Encode(SKEncodedImageFormat.Png, BestQuality);
            return Task.FromResult<ResourceContent?>(new ResourceContent(data.ToArray()));
        }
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
            Assert.Equal("blue red white", PagePixels.Describe(await viewer.Paginate(CreateOptions(), Token)));
            Assert.Single(provider.Requests);
            Assert.Same(document, viewer.Document);
            viewer.Clear();
            Assert.Empty((await viewer.Paginate(CreateOptions(), Token)).PageSizes);
        });
    }

    // In the first encoding, Hebrew letters already have the order of the screen, so the first one
    // is on the left. It has a red background here.
    [Theory]
    [InlineData("iso-8859-8", true)]
    [InlineData("iso-8859-8-i", false)]
    public Task PagesKeepTheOrderOfHebrewLetters(string charset, bool isFirstOnTheLeft)
    {
        return ViewerWindow.Run("", async window =>
        {
            const string Letters = "<div style='font: 40px/40px Arial'><b style='background: #f00'>\u00E0</b><b style='background: #00f'>\u00E1</b></div>";
            var viewer = window.Viewer;
            await viewer.Load(Encoding.Latin1.GetBytes(Reset + Letters), charset);
            var options = CreateOptions();
            options.PrintBackgrounds = true;
            var color = PagePixels.FindColor(await viewer.Paginate(options, Token), 0, 1, 1);
            var expected = isFirstOnTheLeft
                ? SKColors.Red
                : SKColors.Blue;
            Assert.Equal(expected, color);
            Assert.Equal((uint)expected, window.FindPixel(1, 1).ToUInt32());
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
            Assert.Contains("white", PagePixels.Describe(await viewer.Paginate(options, Token)));
            selection.SetBaseAndExtent(document.FindElementById("s")!.FirstChild!, 0, document.FindElementById("e")!.FirstChild!, 1);
            Assert.Equal(expected, PagePixels.Describe(await viewer.Paginate(options, Token)));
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
            Assert.Equal("white red white", PagePixels.Describe(await editor.Paginate(CreateOptions(), Token)));
        });
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static PrintOptions CreateOptions()
    {
        return new PrintOptions { PaperSize = new PaperSize(100, 100), Margins = new PageMargins(0) };
    }
}
