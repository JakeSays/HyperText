using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Fonts;
using HyperText.Layout.Placements;
using HyperText.Layout.Scrolling;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Layout.Tests.Engine;

// The rectangle, the settings and the lifetime of the public entry point of the library
public sealed class LayoutEngineTests
{
    [Fact]
    public async Task PlacesContainPositionOfRectangle()
    {
        using var page = new EnginePage("<div id=a style='margin: 5px; height: 20px'>x</div>");
        var layout = await page.Layout(new RectangleF(100, 50, 400, 300), TestContext.Current.CancellationToken);
        Assert.Equal("105,55 390x20", page.DescribeBounds(layout, "a"));
        Assert.Equal("105,55 390x20", EnginePage.Describe(page.FindBox(layout, "a").Bounds));
        Assert.Equal("100,50 400x30", EnginePage.Describe(layout.ContentBounds));
        var text = layout.DrawingOrder.Single(static item => item.Text is not null);
        Assert.Equal("105,55 10x10", EnginePage.Describe(text.Bounds));
        Assert.Equal(63, text.Text!.Baseline);
    }

    [Theory]
    [InlineData(50, 2)]
    [InlineData(90, 1)]
    public async Task WidthBreaksLines(float width, int expectedLineCount)
    {
        using var page = new EnginePage("<div id=a>xxxx xxxx</div>");
        var layout = await page.Layout(width);
        Assert.Equal(expectedLineCount, page.FindBox(layout, "a").Lines.Length);
    }

    [Fact]
    public async Task HeightOnlyMattersForSomeStyles()
    {
        using var page = new EnginePage(
            "<div id=a style='height: 50vh'></div><div id=b style='position: fixed; bottom: 0; height: 10px; width: 10px'></div><div id=c>x</div>");
        var layout = await page.Layout(400, 100);
        Assert.Equal("0,0 400x50", page.DescribeBounds(layout, "a"));
        Assert.Equal("0,90 10x10", page.DescribeBounds(layout, "b"));
        Assert.Equal("0,50 400x10", page.DescribeBounds(layout, "c"));
        layout = await page.Layout(400, 200);
        Assert.Equal("0,0 400x100", page.DescribeBounds(layout, "a"));
        Assert.Equal("0,190 10x10", page.DescribeBounds(layout, "b"));
    }

    [Fact]
    public async Task LongContentContinuesBelowRectangle()
    {
        using var page = new EnginePage("<div id=a style='height: 1000px; width: 500px'></div>");
        var layout = await page.Layout(new RectangleF(10, 20, 400, 0), TestContext.Current.CancellationToken);
        Assert.Equal("10,20 500x1000", EnginePage.Describe(layout.ContentBounds));
        Assert.Equal("10,20 400x0", EnginePage.Describe(layout.Area));
    }

    [Fact]
    public async Task RulesDependOnRectangle()
    {
        using var page = new EnginePage(
            "<style>#a { height: 10px } @media (max-width: 300px) { #a { height: 20px } } @container (max-width: 100px) { #b { height: 30px } }"
            + "main { container-type: inline-size }</style><div id=a></div><main><div id=b></div></main>");
        Assert.Equal("0,0 400x10", page.DescribeBounds(await page.Layout(), "a"));
        var layout = await page.Layout(100);
        Assert.Equal("0,0 100x20", page.DescribeBounds(layout, "a"));
        Assert.Equal("0,20 100x30", page.DescribeBounds(layout, "b"));
    }

    [Fact]
    public async Task ResultStaysSameWithoutChanges()
    {
        using var page = new EnginePage("<div id=a>x</div>");
        var first = await page.Layout();
        Assert.Same(first, await page.Layout());
        var moved = await page.Layout(new RectangleF(1, 2, 400, 300), TestContext.Current.CancellationToken);
        Assert.NotSame(first, moved);
        Assert.Equal("1,2 400x10", page.DescribeBounds(moved, "a"));
    }

    [Fact]
    public async Task ChangeOfDocumentAppliesToNextLayout()
    {
        using var page = new EnginePage("<div id=a>x</div><div id=b>x</div>");
        var first = await page.Layout();
        page.GetElement("a").SetAttribute("style", "height: 30px");
        page.GetElement("b").TextContent = "xxx";
        var second = await page.Layout();
        Assert.Equal("0,30 400x10", page.DescribeBounds(second, "b"));
        Assert.Equal("xxx", second.DrawingOrder.Last().Text!.Text);

        // The old result does not change.
        Assert.Equal("0,10 400x10", page.DescribeBounds(first, "b"));
        Assert.Equal("x", first.DrawingOrder.Last().Text!.Text);
    }

    [Fact]
    public async Task ResultOutlivesEngine()
    {
        PageLayout layout;
        using (var page = new EnginePage("<div id=a>abc</div>"))
        {
            layout = await page.Layout();
        }

        var text = layout.DrawingOrder.Single(static item => item.Text is not null).Text!;
        Assert.Equal("abc", text.Text);
        Assert.Equal([0f, 10f, 20f], text.Glyphs.Single().Glyphs.Select(static glyph => MathF.Round(glyph.Position.X)));
        Assert.Equal("Ahem", text.Glyphs.Single().Font.FamilyName);
        Assert.NotEmpty(text.Glyphs.Single().Font.ReadFile());
    }

    [Theory]
    [InlineData(0, 0, 0, 10)]
    [InlineData(0, 0, -1, 10)]
    [InlineData(0, 0, 10, -1)]
    [InlineData(float.NaN, 0, 10, 10)]
    [InlineData(0, float.PositiveInfinity, 10, 10)]
    [InlineData(0, 0, float.PositiveInfinity, 10)]
    [InlineData(0, 0, 10, float.NaN)]
    public async Task ImpossibleRectanglesThrow(float x, float y, float width, float height)
    {
        using var page = new EnginePage("x");
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => page.Layout(new RectangleF(x, y, width, height), TestContext.Current.CancellationToken));

        // The engine stays usable.
        Assert.NotEmpty((await page.Layout()).DrawingOrder);
    }

    [Fact]
    public void LayoutWithoutHostIsCompleteAtOnce()
    {
        using var page = new EnginePage("<link rel=stylesheet href=a.css><img src=b.png>");
        Assert.True(page.Layout().IsCompletedSuccessfully);
    }

    [Fact]
    public async Task EngineIsLockedDuringLayout()
    {
        var delay = new TaskCompletionSource();
        var host = new TestHost { Delay = delay.Task };
        using var page = new EnginePage("<link rel=stylesheet href=a.css><div id=a>x</div>", host);
        var running = page.Layout();
        Assert.False(running.IsCompleted);
        await Assert.ThrowsAsync<InvalidOperationException>(() => page.Layout());
        Assert.Throws<InvalidOperationException>(() => page.Engine.GetValue(page.GetElement("a"), "color"));
        Assert.Throws<InvalidOperationException>(page.Engine.ReloadResources);
        Assert.Throws<InvalidOperationException>(() => page.Engine.ChangeOptions(new LayoutOptions()));
        Assert.Throws<InvalidOperationException>(() => page.Engine.FindStyleSheets());
        delay.SetResult();
        Assert.Equal("0,0 400x10", page.DescribeBounds(await running, "a"));
        Assert.Equal("rgb(0, 0, 0)", page.Engine.GetValue(page.GetElement("a"), "color"));
    }

    [Fact]
    public async Task CanceledLayoutCanStartAgain()
    {
        using var page = new EnginePage("<div id=a>x</div>");
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => page.Layout(new RectangleF(0, 0, 400, 300), source.Token));
        Assert.Equal("0,0 400x10", page.DescribeBounds(await page.Layout(), "a"));
    }

    [Fact]
    public async Task CancellationAlsoEndsRequests()
    {
        var delay = new TaskCompletionSource();
        var host = new TestHost();
        host.Add("https://example.com/a.css", "#a { height: 30px }");
        using var page = new EnginePage("<link rel=stylesheet href=a.css><div id=a>x</div>", host);
        using var source = new CancellationTokenSource();
        host.Delay = delay.Task.WaitAsync(source.Token);
        var running = page.Layout(new RectangleF(0, 0, 400, 300), source.Token);
        Assert.False(host.LastToken.IsCancellationRequested);
        await source.CancelAsync();
        Assert.True(host.LastToken.IsCancellationRequested);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);

        // The file does not count as missing, because the request has not ended.
        host.Delay = null;
        Assert.Equal("0,0 400x30", page.DescribeBounds(await page.Layout(), "a"));
    }

    [Fact]
    public async Task DocumentHasOneEngine()
    {
        var document = EnginePage.Parse("<div style='height: 10px'></div>");
        var area = new RectangleF(0, 0, 10, 10);
        using (var first = EnginePage.CreateEngine(document))
        {
            Assert.Throws<InvalidOperationException>(() => EnginePage.CreateEngine(document));
            Assert.NotNull(await first.Layout(area, TestContext.Current.CancellationToken));
        }

        using var second = EnginePage.CreateEngine(document);
        Assert.Same(document, second.Document);
        Assert.NotNull(await second.Layout(area, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DisposedEngineThrows()
    {
        var page = new EnginePage("<div id=a>x</div>");
        var layout = await page.Layout();
        page.Dispose();
        page.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => page.Layout());
        Assert.Throws<ObjectDisposedException>(() => page.Engine.GetValue(page.GetElement("a"), "color"));
        Assert.Throws<ObjectDisposedException>(() => page.Engine.GetValue(layout.Root, "color"));
    }

    [Fact]
    public async Task PixelsOfScreenChangeBorders()
    {
        // Browsers cut the width of a border down to whole pixels.
        using var page = new EnginePage("<div id=a style='border: 1.5px solid; height: 10px'></div>");
        Assert.Equal(1, page.FindBox(await page.Layout(), "a").Borders.Top);
        page.Engine.ChangeOptions(new LayoutOptions { PixelRatio = 2 });
        var layout = await page.Layout();
        Assert.Equal(1.5f, page.FindBox(layout, "a").Borders.Top);
        Assert.Equal("0,0 400x13", page.DescribeBounds(layout, "a"));
        Assert.Equal("0,0 400x300", EnginePage.Describe(layout.Area));
    }

    [Fact]
    public async Task OptionsOfUserHaveEffect()
    {
        const string Markup = "<html style='color-scheme: light dark'><style>#b { height: 5px } @media (prefers-reduced-motion) { #b { height: 7px } }</style>"
            + "<div id=a style='width: 1em; height: 1em'></div><div id=b></div>";
        var document = EnginePage.Parse(Markup);
        using var engine = EnginePage.CreateEngine(document);
        var area = new RectangleF(0, 0, 100, 100);
        var layout = await engine.Layout(area, TestContext.Current.CancellationToken);
        Assert.Equal("8,8 16x16", EnginePage.Describe(layout.FindBounds(document.FindById("a")!)));
        Assert.Equal("rgb(255, 255, 255)", layout.CanvasColor);
        engine.ChangeOptions(new LayoutOptions
        {
            DefaultFontSize = 20,
            UseDarkColors = true,
            ReduceMotion = true,
            UserStyleSheet = "body { margin: 0 }",
        });
        layout = await engine.Layout(area, TestContext.Current.CancellationToken);
        Assert.Equal("0,0 20x20", EnginePage.Describe(layout.FindBounds(document.FindById("a")!)));
        Assert.Equal("0,20 100x7", EnginePage.Describe(layout.FindBounds(document.FindById("b")!)));
        Assert.Equal("rgb(18, 18, 18)", layout.CanvasColor);

        // Rules of the user are only stronger than those of the document if they are important.
        engine.ChangeOptions(new LayoutOptions { UserStyleSheet = "#b { height: 9px !important; width: 50px }" });
        layout = await engine.Layout(area, TestContext.Current.CancellationToken);
        Assert.Equal("8,24 50x9", EnginePage.Describe(layout.FindBounds(document.FindById("b")!)));
    }

    [Fact]
    public async Task EngineCopiesOptions()
    {
        var options = new LayoutOptions { DefaultFontSize = 20 };
        using var page = new EnginePage("<div id=a style='font-size: medium; height: 1em'></div>", options: options);
        options.DefaultFontSize = 30;
        Assert.Equal("0,0 400x20", page.DescribeBounds(await page.Layout(), "a"));
    }

    [Fact]
    public async Task ScrollBarsNeedRoom()
    {
        const string Markup = "<div style='width: 100px; height: 50px; overflow: auto'><div id=a style='height: 100px'></div></div>";
        using var page = new EnginePage(Markup, options: new LayoutOptions { ScrollBars = ScrollbarKind.Hidden });
        var layout = await page.Layout();
        Assert.Equal("0,0 100x100", page.DescribeBounds(layout, "a"));
        Assert.DoesNotContain(layout.DrawingOrder, static item => item.Kind is DrawingItemKind.ScrollBar);
        page.Engine.ChangeOptions(new LayoutOptions { ScrollBars = ScrollbarKind.Standard });
        layout = await page.Layout();
        Assert.Equal("0,0 85x100", page.DescribeBounds(layout, "a"));
        var bar = layout.DrawingOrder.Single(static item => item.Kind is DrawingItemKind.ScrollBar).ScrollBar!;
        Assert.False(bar.IsHorizontal);
        Assert.False(bar.IsOverlay);
        Assert.Equal("85,0 15x50", EnginePage.Describe(bar.Bounds));
        Assert.True(bar.Bounds.Contains(bar.Thumb));
    }

    [Theory]
    [InlineData(0, 16)]
    [InlineData(-1, 16)]
    [InlineData(double.NaN, 16)]
    [InlineData(double.PositiveInfinity, 16)]
    [InlineData(1, -1)]
    [InlineData(1, double.NaN)]
    public void ImpossibleOptionsThrow(double pixelRatio, double fontSize)
    {
        var options = new LayoutOptions { PixelRatio = pixelRatio, DefaultFontSize = fontSize };
        using var page = new EnginePage("x");
        Assert.Throws<ArgumentOutOfRangeException>(() => page.Engine.ChangeOptions(options));

        // The constructor does not reserve the document if it fails.
        var document = EnginePage.Parse("x");
        Assert.Throws<ArgumentOutOfRangeException>(() => new LayoutEngine(document, new FontCollection(false), options: options));
        using var engine = EnginePage.CreateEngine(document);
        Assert.Same(document, engine.Document);
    }

    [Fact]
    public async Task ValuesBelongToElementsAndPlacements()
    {
        using var page = new EnginePage(
            "<style>#a { color: red } #a::first-line { color: blue } #a::before { content: 'xx'; color: lime } #b { display: none; color: aqua }</style>"
            + "<div id=a>xx xx</div><div id=b></div>");
        var layout = await page.Layout(50);
        Assert.Equal("rgb(255, 0, 0)", page.Engine.GetValue(page.GetElement("a"), "color"));
        Assert.Equal("auto", page.Engine.GetValue(page.GetElement("a"), "width"));
        Assert.Equal("rgb(0, 255, 255)", page.Engine.GetValue(page.GetElement("b"), "color"));
        Assert.Equal("rgb(0, 255, 0)", page.Engine.FindPartValue(page.GetElement("a"), "::before", "color"));
        Assert.Null(page.Engine.FindPartValue(page.GetElement("a"), "::after", "color"));
        var colors = layout.DrawingOrder
            .Where(static item => item.Text is not null)
            .Select(item => $"{item.Text!.Text}{item.Placement.Part} {page.Engine.GetValue(item, "color")}");
        Assert.Equal(["xx::before rgb(0, 255, 0)", "xx rgb(0, 0, 255)", "xx rgb(255, 0, 0)"], colors);
        Assert.Throws<ArgumentException>(() => page.Engine.GetValue(page.GetElement("a"), "wrong-name"));
        Assert.Throws<ArgumentException>(() => page.Engine.GetValue(layout.Root, "wrong-name"));
    }

    // The value of a result is that at the time of the layout, but an element has its current one.
    [Fact]
    public async Task ValuesOfResultDoNotChange()
    {
        using var page = new EnginePage("<div id=a style='color: red'>x</div>");
        var layout = await page.Layout();
        page.GetElement("a").SetAttribute("style", "color: blue");
        Assert.Equal("rgb(0, 0, 255)", page.Engine.GetValue(page.GetElement("a"), "color"));
        Assert.Equal("rgb(255, 0, 0)", page.Engine.GetValue(page.FindBox(layout, "a"), "color"));
    }

    [Fact]
    public async Task ChangesOfRulesHaveEffect()
    {
        using var page = new EnginePage("<div id=a>x</div>");
        Assert.Equal("0,0 400x10", page.DescribeBounds(await page.Layout(), "a"));
        page.Engine.FindStyleSheets().Single().InsertRule(0, "#a { height: 40px }");
        Assert.Equal("0,0 400x40", page.DescribeBounds(await page.Layout(), "a"));
    }

    [Fact]
    public async Task LimitsHaveEffect()
    {
        const string Markup = "<div style='columns: 4; column-fill: auto; height: 10px; width: 400px; column-gap: 0'><div id=a>x<br>x<br>x<br>x</div></div>";
        using var page = new EnginePage(Markup);
        Assert.Equal(4, (await page.Layout()).FindBoxes(page.GetElement("a")).Length);
        using var limitedPage = new EnginePage(Markup, limits: new LayoutLimits(maximumColumnCount: 2));

        // The last column contains everything beyond the limit.
        Assert.Equal(3, (await limitedPage.Layout()).FindBoxes(limitedPage.GetElement("a")).Length);
    }

    // SVG and XHTML files are documents, too.
    [Fact]
    public async Task DrawingIsDocument()
    {
        const string Markup = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'><rect id='a' x='1' y='2' width='3' height='4'/></svg>";
        var document = new XmlParser(new XmlParserOptions()).ParseDocument(Markup, "image/svg+xml", TestContext.Current.CancellationToken).Document;
        using var engine = EnginePage.CreateEngine(document);
        var layout = await engine.Layout(new RectangleF(0, 0, 100, 100), TestContext.Current.CancellationToken);
        Assert.Equal("10,20 30x40", EnginePage.Describe(layout.FindBounds(document.FindById("a")!)));
        Assert.Empty(layout.FindBoxes(document.FindById("a")!));
    }
}
