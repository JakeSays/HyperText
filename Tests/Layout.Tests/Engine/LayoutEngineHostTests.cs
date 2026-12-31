using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using HyperText.Layout.Loading;
using HyperText.Layout.Placements;
using Xunit;

namespace HyperText.Layout.Tests.Engine;

// What the engine needs from the application, and the results if the application does not have it
public sealed class LayoutEngineHostTests
{
    private const string Folder = "https://example.com/";

    // An image with a width of 30 and a height of 20 pixels. The size is at the start, so the
    // pixels can be missing.
    private static readonly byte[] GifFile = [.. "GIF89a"u8, 30, 0, 20, 0, 0, 0, 0, 0x2C, 0, 0, 0, 0, 30, 0, 20, 0, 0, 2, 0, 0x3B];

    private static string DescribeKinds(PageLayout page)
    {
        return string.Join(", ", page.DrawingOrder.Where(static item => item.Group is null).Select(static item => item.Kind));
    }

    // The pixels of an image whose right half is transparent
    private static byte[] CreateLeftHalf(Size size)
    {
        var result = new byte[size.Width * size.Height];
        for (var y = 0; y < size.Height; y++)
        {
            result.AsSpan(y * size.Width, size.Width / 2).Fill(byte.MaxValue);
        }

        return result;
    }

    // Files can refer to further files, so the engine needs several layouts.
    [Fact]
    public async Task EveryFileHasOneRequest()
    {
        var host = new TestHost();
        host.Add(Folder + "a.css", "@import 'styles/b.css'; #a { width: 50px }");
        host.Add(Folder + "styles/b.css", "@font-face { font-family: x; src: url(x.woff) } #a { height: 7px } #b { font-family: x } #b::before { content: url(c.gif) }");
        host.Add(Folder + "styles/c.gif", GifFile);
        host.Add(Folder + "d.gif", GifFile);
        using var page = new EnginePage(
            "<link rel=stylesheet href=a.css><div id=a></div><div id=b>x</div><img id=c src=d.gif#x style='display: block'><img src=d.gif><img src=missing.gif>",
            host);
        var layout = await page.Layout();
        Assert.Equal("0,0 50x7", page.DescribeBounds(layout, "a"));
        Assert.Equal("30x20", page.DescribeBounds(layout, "c").Split(' ')[1]);
        string[] expected =
        [
            "Font https://example.com/styles/x.woff",
            "Image https://example.com/d.gif",
            "Image https://example.com/missing.gif",
            "Image https://example.com/styles/c.gif",
            "StyleSheet https://example.com/a.css",
            "StyleSheet https://example.com/styles/b.css",
        ];
        Assert.Equal(expected, host.Requests.Order(StringComparer.Ordinal));
        var request = host.RequestDetails.Single(static request => request.Uri is "styles/b.css");
        Assert.Equal(Folder + "styles/b.css", request.ResolvedUri);

        // Nothing is new, so nobody needs the files again.
        page.GetElement("a").TextContent = "x";
        await page.Layout();
        Assert.Equal(expected.Length, host.Requests.Count);
    }

    [Fact]
    public async Task RequestContainsSizeOfImage()
    {
        var host = new TestHost();
        using var page = new EnginePage("<img src=a.gif width=1 height=2><img src=b.gif>", host);
        await page.Layout();
        Assert.Equal(1, host.RequestDetails[0].Width);
        Assert.Equal(2, host.RequestDetails[0].Height);
        Assert.Null(host.RequestDetails[1].Width);
        Assert.Null(host.RequestDetails[1].Height);
    }

    // The places on the page do not depend on these images, and the application finds their URIs in
    // the values of the properties.
    [Fact]
    public async Task ImagesOfBackgroundsHaveNoRequest()
    {
        var host = new TestHost();
        using var page = new EnginePage(
            "<div id=a style='height: 10px; background: url(a.gif); border-image: url(b.gif) 1; mask-image: url(c.gif)'></div>", host);
        var layout = await page.Layout();
        Assert.Empty(host.Requests);
        var box = layout.DrawingOrder.Single(static item => item.Kind is DrawingItemKind.Box);
        Assert.Equal("url(\"https://example.com/a.gif\")", page.Engine.GetValue(box, "background-image"));
        Assert.Equal(DrawnParts.Background | DrawnParts.Border, box.Parts);
    }

    [Fact]
    public async Task ReloadRepeatsFailedRequests()
    {
        var host = new TestHost();
        host.Add(Folder + "a.gif", GifFile);
        host.Add(Folder + "b.gif", ResourceContent.NotDownloaded);
        using var page = new EnginePage(
            "<link rel=stylesheet href=a.css><style>@font-face { font-family: x; src: url(x.woff) }</style>"
            + "<div id=a style='font-family: x'>x</div><img src=a.gif><img id=b src=b.gif style='display: block'><img src=c.gif>",
            host);
        await page.Layout();
        Assert.Equal(5, host.Requests.Count);
        host.Requests.Clear();
        host.Add(Folder + "a.css", "#a { height: 50px }");
        host.Add(Folder + "b.gif", GifFile);
        page.Engine.ReloadResources();
        var layout = await page.Layout();
        string[] expected = ["Font x.woff", "Image b.gif", "Image c.gif", "StyleSheet a.css"];
        Assert.Equal(expected, host.Requests.Select(static request => request.Replace(Folder, "")).Order(StringComparer.Ordinal));
        Assert.Equal("0,0 400x50", page.DescribeBounds(layout, "a"));
        Assert.EndsWith(" 30x20", page.DescribeBounds(layout, "b"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MissingImagesHaveSymbols()
    {
        const string Markup = "<img src=a.gif width=50 height=40>";
        var host = new TestHost();
        using (var page = new EnginePage(Markup, host))
        {
            Assert.Contains("BrokenImage", DescribeKinds(await page.Layout()), StringComparison.Ordinal);
        }

        host.Add(Folder + "a.gif", ResourceContent.NotDownloaded);
        using (var page = new EnginePage(Markup, host))
        {
            Assert.Contains("ImagePlaceholder", DescribeKinds(await page.Layout()), StringComparison.Ordinal);
            page.Engine.ChangeOptions(new LayoutOptions { ShowImagePlaceholders = false });
            Assert.Contains("BrokenImage", DescribeKinds(await page.Layout()), StringComparison.Ordinal);
        }

        // Nobody can say whether the image exists.
        using (var page = new EnginePage(Markup))
        {
            Assert.Contains("ImagePlaceholder", DescribeKinds(await page.Layout()), StringComparison.Ordinal);
        }

        host.Add(Folder + "a.gif", GifFile);
        using (var page = new EnginePage(Markup, host))
        {
            var layout = await page.Layout();
            Assert.Equal("Image", DescribeKinds(layout));
            var image = layout.DrawingOrder.Single(static item => item.Kind is DrawingItemKind.Image).Box!;
            Assert.Equal(Folder + "a.gif", image.ImageUri);
            Assert.Equal("0,0 50x40", EnginePage.Describe(image.ContentBounds));
        }
    }

    // Images whose data is in the document do not need the application.
    [Fact]
    public async Task EmbeddedImageHasNoRequest()
    {
        var host = new TestHost();
        var uri = "data:image/gif;base64," + Convert.ToBase64String(GifFile);
        using var page = new EnginePage($"<img id=a src='{uri}'>", host);
        var layout = await page.Layout();
        Assert.Equal("0,0 30x20", page.DescribeBounds(layout, "a"));
        Assert.Equal(uri, page.FindBox(layout, "a").ImageUri);
        Assert.Empty(host.Requests);
        using var otherPage = new EnginePage($"<img id=a src='{uri}'>");
        Assert.Equal("0,0 30x20", otherPage.DescribeBounds(await otherPage.Layout(), "a"));
    }

    [Fact]
    public async Task ApplicationChoosesFormat()
    {
        const string Markup = "<picture><source srcset=a.jxl type=image/jxl><img src=b.gif></picture>";
        var host = new TestHost();
        using (var page = new EnginePage(Markup, host))
        {
            await page.Layout();
        }

        Assert.Equal(["Image https://example.com/b.gif"], host.Requests);
        host.Requests.Clear();
        host.FindSupport = static type => type is "image/jxl";
        host.Add(Folder + "a.jxl", "unknown bytes");
        host.FindSize = static _ => new Size(70, 60);
        using (var page = new EnginePage(Markup, host))
        {
            var layout = await page.Layout();
            Assert.Equal("0,0 70x60", EnginePage.Describe(layout.DrawingOrder.Single(static item => item.Kind is DrawingItemKind.Image).Bounds));
        }

        Assert.Equal(["Image https://example.com/a.jxl"], host.Requests);
        Assert.Equal([Folder + "a.jxl"], host.SizeCalls);
    }

    // The engine reads the size of all usual formats itself. A size that is not possible shows that
    // the file is not an image.
    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, -1)]
    public async Task ApplicationOnlyFindsUnknownSizes(int width, int height)
    {
        var host = new TestHost { FindSize = _ => new Size(width, height) };
        host.Add(Folder + "a.gif", GifFile);
        host.Add(Folder + "b.png", "unknown bytes");
        using var page = new EnginePage("<img src=a.gif style='display: block'><img src=b.png width=50 height=50>", host);
        Assert.Equal("Image", DescribeKinds(await page.Layout()).Split(", ")[0]);
        Assert.Equal([Folder + "b.png"], host.SizeCalls);
        Assert.Contains("BrokenImage", DescribeKinds(await page.Layout()), StringComparison.Ordinal);
    }

    // Only the left half of the image is visible, so the text starts there.
    [Theory]
    [InlineData(true, 15)]
    [InlineData(false, 30)]
    public async Task TextFlowsAroundVisiblePart(bool isKnown, int expectedLeft)
    {
        var host = new TestHost();
        host.Add(Folder + "a.gif", GifFile);
        if (isKnown)
        {
            host.FindAlpha = CreateLeftHalf;
        }

        using var page = new EnginePage("<img src=a.gif style='float: left; shape-outside: url(a.gif)'>x", host);
        var layout = await page.Layout();
        Assert.Equal($"{expectedLeft},0 10x10", EnginePage.Describe(layout.DrawingOrder.Single(static item => item.Text is not null).Bounds));
        Assert.Contains(Folder + "a.gif 30 x 20", host.AlphaCalls);
    }

    [Fact]
    public async Task WrongNumberOfPixelsHasNoEffect()
    {
        var host = new TestHost { FindAlpha = static _ => [1, 2, 3] };
        host.Add(Folder + "a.gif", GifFile);
        using var page = new EnginePage("<img src=a.gif style='float: left; shape-outside: url(a.gif)'>x", host);
        var layout = await page.Layout();
        Assert.Equal("30,0 10x10", EnginePage.Describe(layout.DrawingOrder.Single(static item => item.Text is not null).Bounds));
    }

    // Gradients do not need the application.
    [Fact]
    public async Task EngineCalculatesGradients()
    {
        using var page = new EnginePage(
            "<div style='float: left; width: 40px; height: 20px; shape-outside: linear-gradient(90deg, black 50%, transparent 50%)'></div>x");
        var layout = await page.Layout();
        Assert.Equal("20,0 10x10", EnginePage.Describe(layout.DrawingOrder.Single(static item => item.Text is not null).Bounds));
    }

    // Errors of the application have the same effect as missing files.
    [Fact]
    public async Task ErrorsOfApplicationDoNotStopLayout()
    {
        const string Markup = "<link rel=stylesheet href=a.css><style>@font-face { font-family: x; src: url(x.woff) }</style>"
            + "<div id=a style='font-family: x'>x</div><picture><source srcset=a.webp type=image/webp><img src=a.png></picture>";
        var host = new TestHost { Fails = true };
        using var page = new EnginePage(Markup, host);
        var layout = await page.Layout();
        Assert.Equal("0,0 400x10", page.DescribeBounds(layout, "a"));
        Assert.Equal(3, host.Requests.Count);
        Assert.Contains("Image https://example.com/a.webp", host.Requests);

        // The image is there, but the methods for its size and its pixels fail.
        host.Fails = false;
        host.Add(Folder + "a.webp", "unknown bytes");
        host.FindSize = static _ => throw new InvalidOperationException("The file is damaged.");
        page.Engine.ReloadResources();
        Assert.Contains("BrokenImage", DescribeKinds(await page.Layout()), StringComparison.Ordinal);
        host.Add(Folder + "a.gif", GifFile);
        host.FindAlpha = static _ => throw new InvalidOperationException("The file is damaged.");
        using var otherPage = new EnginePage("<img src=a.gif style='float: left; shape-outside: url(a.gif)'>x", host);
        layout = await otherPage.Layout();
        Assert.Equal("30,0 10x10", EnginePage.Describe(layout.DrawingOrder.Single(static item => item.Text is not null).Bounds));
    }

    // The engine lays out SVG images itself, so it also finds their size.
    [Fact]
    public async Task DrawingHasSize()
    {
        var host = new TestHost();
        host.Add(Folder + "a.svg", "<svg xmlns='http://www.w3.org/2000/svg' width='40' height='30'><rect width='5' height='5'/></svg>");
        using var page = new EnginePage("<img id=a src=a.svg>", host);
        var layout = await page.Layout();
        Assert.Equal("0,0 40x30", page.DescribeBounds(layout, "a"));
        Assert.Empty(host.SizeCalls);
        Assert.Equal("Image", DescribeKinds(layout));
    }
}
