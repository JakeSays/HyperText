using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using HyperText.Dom;
using HyperText.Layout.Loading;
using HyperText.Painting.Loading;
using HyperText.Parsing;
using SkiaSharp;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// What an application needs to connect a page with something of its own
public sealed class ElementPlaceTests
{
    private const string Markup = """
        <div id=a style='height: 100px'></div>
        <p id=b style='margin: 0; height: 50px'><span id=c>text</span></p>
        <div id=d style='height: 2000px'><div id=e style='position: absolute; left: 30px; top: 40px; width: 10px; height: 20px'></div></div>
        <div id=f style='height: 1000px'></div>
        <i id=g hidden>x</i>
        """;

    // The same picture for each request
    private sealed class CountingProvider : ResourceProvider
    {
        public int Count { get; private set; }

        public override Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken)
        {
            Count++;
            using var bitmap = new SKBitmap(20, 20);
            bitmap.Erase(SKColors.Red);
            using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            return Task.FromResult<ResourceContent?>(new ResourceContent(data.ToArray()));
        }
    }

    [Fact]
    public Task FindsPlaces()
    {
        return ViewerWindow.Run(Markup, static window =>
        {
            var width = window.Viewer.Bounds.Width;
            Assert.Equal(new Rect(0, 100, width, 50), window.Viewer.FindBounds(FindElement(window, "b")));
            Assert.Equal(new Rect(30, 40, 10, 20), window.Viewer.FindBounds(FindElement(window, "e")));
            Assert.Null(window.Viewer.FindBounds(FindElement(window, "g")));
            var text = window.Viewer.FindBounds(FindElement(window, "c"))!.Value;
            Assert.InRange(text.Top, 100, 110);
            Assert.InRange(text.Width, 10, 40);
        });
    }

    // The application does not have to wait for the next layout.
    [Fact]
    public Task PlacesFollowChanges()
    {
        return ViewerWindow.Run(Markup, static window =>
        {
            FindElement(window, "a").SetAttribute("style", "height: 120px");
            Assert.Equal(120, window.Viewer.FindBounds(FindElement(window, "b"))!.Value.Top);
            FindElement(window, "a").Remove();
            Assert.Equal(0, window.Viewer.FindBounds(FindElement(window, "b"))!.Value.Top);
            Assert.Null(window.Viewer.FindBounds(window.Viewer.Document!.CreateElement("p")));
        });
    }

    [Fact]
    public Task FindsElements()
    {
        return ViewerWindow.Run(Markup, static window =>
        {
            Assert.Equal("c", window.Viewer.FindElement(new Point(5, 110))!.GetAttribute("id"));
            Assert.Equal("b", window.Viewer.FindElement(new Point(300, 110))!.GetAttribute("id"));
            Assert.Equal("e", window.Viewer.FindElement(new Point(35, 45))!.GetAttribute("id"));
            Assert.Null(window.Viewer.FindElement(new Point(-1, 5)));
        });
    }

    [Fact]
    public Task ScrollsToElement()
    {
        return ViewerWindow.Run(Markup, static window =>
        {
            window.Viewer.ScrollTo(FindElement(window, "f"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2150, window.Scroller.Offset.Y);
            window.Viewer.ScrollTo(FindElement(window, "b"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(100, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task DisplaysDocumentOfApplication()
    {
        return ViewerWindow.Run("", static async window =>
        {
            var document = Parse("<body style='margin: 0'><div id=a style='height: 50px; background: red'></div>");
            var outcome = await window.Viewer.Load(document, "https://example.com/page.html");
            Assert.Equal(LoadOutcome.Complete, outcome);
            Assert.Same(document, window.Viewer.Document);
            Assert.Equal("https://example.com/page.html", document.Uri);
            Assert.Equal(Colors.Red, window.FindPixel(10, 10));
            FindElement(window, "a").SetAttribute("style", "height: 50px; background: blue");
            Assert.Equal(Colors.Blue, window.FindPixel(10, 10));
        });
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public Task NextVersionCanKeepFiles(bool keepFiles, int expectedCount)
    {
        return ViewerWindow.Run("", async window =>
        {
            const string Html = "<body style='margin: 0'><img src='https://example.com/a.png'>";
            var provider = new CountingProvider();
            window.Viewer.ResourceProvider = provider;
            await window.Viewer.Load(Parse(Html));
            await window.WaitForFiles();
            await window.Viewer.Load(Parse(Html), null, keepFiles);
            await window.WaitForFiles();
            Assert.Equal(expectedCount, provider.Count);
            Assert.Equal(Colors.Red, window.FindPixel(10, 10));
        });
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument("<!DOCTYPE html>" + markup, TestContext.Current.CancellationToken).Document;
    }

    private static Element FindElement(ViewerWindow window, string id)
    {
        return window.Viewer.Document!.FindElementById(id)!;
    }
}
