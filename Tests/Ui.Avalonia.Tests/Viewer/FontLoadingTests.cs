using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Threading;
using HyperText.Layout.Loading;
using HyperText.Painting.Loading;
using HyperText.Painting.Printing;
using HyperText.Painting.Tests.Printing;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// The letters of the font are twice as wide as usual ones, so the red area only covers the middle
// of the page with it.
public sealed class FontLoadingTests
{
    private const string Markup = """
        <!DOCTYPE html>
        <style>
            @font-face { font-family: web; src: url(cid:font) }
            body { margin: 0 }
            p { margin: 0; width: max-content; height: 30px; font: 20px web; color: transparent; background: #f00; print-color-adjust: exact }
        </style>
        <p>AA</p>
        """;

    private sealed class FontProvider : ResourceProvider
    {
        private readonly bool _hasFont;

        public List<string> Requests { get; } = [];

        // The test finishes this when the file can arrive.
        public TaskCompletionSource Delivery { get; } = new();

        public FontProvider(bool hasFont)
        {
            _hasFont = hasFont;
        }

        public override async Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Kind} {request.Uri}");
            await Delivery.Task;
            return _hasFont
                ? new ResourceContent(await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "TestData", "mark-a.ttf"), cancellationToken))
                : null;
        }
    }

    // The text is visible in another font until the file arrives.
    [Fact]
    public Task ViewerDisplaysFontAfterArrival()
    {
        return ViewerWindow.Run("", async window =>
        {
            var provider = new FontProvider(true);
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load(Markup);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Font cid:font"], provider.Requests);
            Assert.True(window.Viewer.IsLoadingResources);
            Assert.Equal(Colors.Red, window.FindPixel(10, 15));
            Assert.Equal(Colors.White, window.FindPixel(50, 15));

            provider.Delivery.SetResult();
            await window.WaitForFiles();
            Assert.Equal(Colors.Red, window.FindPixel(50, 15));

            // A printed page uses the file that is there already.
            var pages = await window.Viewer.Paginate(CreateOptions(), TestContext.Current.CancellationToken);
            Assert.Equal("red white", PagePixels.DescribeColumn(pages, 0, 50));
            Assert.Single(provider.Requests);
        });
    }

    // Most hosts first block files from the internet. The message requests them again after the
    // permission of the user.
    [Fact]
    public Task ReloadRequestsMissingFont()
    {
        return ViewerWindow.Run("", async window =>
        {
            var blocker = new FontProvider(false);
            blocker.Delivery.SetResult();
            window.Viewer.ResourceProvider = blocker;
            await window.Viewer.Load(Markup);
            await window.WaitForFiles();
            Assert.Equal(Colors.White, window.FindPixel(50, 15));

            var provider = new FontProvider(true);
            provider.Delivery.SetResult();
            window.Viewer.ResourceProvider = provider;
            window.Viewer.ReloadResources();
            Dispatcher.UIThread.RunJobs();
            await window.WaitForFiles();
            Assert.Equal(["Font cid:font"], provider.Requests);
            Assert.Equal(Colors.Red, window.FindPixel(50, 15));
        });
    }

    [Theory]
    [InlineData(true, "red white")]
    [InlineData(false, "white")]
    public async Task PrintedMessageRequestsFont(bool hasFont, string expected)
    {
        var provider = new FontProvider(hasFont);
        provider.Delivery.SetResult();
        var document = new PrintableDocument(Markup) { ResourceProvider = provider };
        var pages = await PaginatedDocument.Create(document, CreateOptions(), TestContext.Current.CancellationToken);
        Assert.Equal(["Font cid:font"], provider.Requests);
        Assert.Equal(expected, PagePixels.DescribeColumn(pages, 0, 50));
    }

    // A message must not be able to change the letters in the header, for example those of the
    // sender's address.
    [Fact]
    public async Task HeaderDoesNotUseFontsOfMessage()
    {
        var provider = new FontProvider(true);
        provider.Delivery.SetResult();
        var options = CreateOptions();
        options.Header = "<style>body { margin: 0 } p { margin: 0; width: max-content; height: 30px; font: 20px web; color: transparent; background: #0f0 }</style><p>AA</p>";
        options.PrintBackgrounds = true;
        var pages = await PaginatedDocument.Create(new PrintableDocument(Markup) { ResourceProvider = provider }, options, TestContext.Current.CancellationToken);
        Assert.Equal("lime red white", PagePixels.DescribeColumn(pages, 0, 1));
        Assert.Equal("white red white", PagePixels.DescribeColumn(pages, 0, 50));
    }

    private static PrintOptions CreateOptions()
    {
        return new PrintOptions { PaperSize = new PaperSize(100, 100), Margins = new PageMargins(0) };
    }
}
