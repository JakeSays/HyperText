using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// While the user changes the width of the window, only the boxes near the visible part of a large
// page follow at once.
public sealed class ResizedPageTests : IDisposable
{
    private const int Width = 600;
    private const int Height = 400;

    private static readonly string[] Blocks =
    [
        "<h2>A title</h2>",
        "<p>A paragraph with enough words for at least two lines, <b>some of them bold</b>, so that its height depends on the width of the window.</p>",
        "<ul><li>first</li><li><p>An item with a paragraph that also needs more than a single line in a narrow window.</p><ul><li>inner</li></ul></li></ul>",
        "<pre><code>a line of code that is much too long for the window and therefore gets a scroll bar, which needs a little room below the text\nend</code></pre>",
        "<table><tr><th>Name</th><th>Description</th></tr><tr><td>one</td><td>The text in this cell has several lines if the table is narrow.</td></tr></table>",
        "<blockquote><p>A quotation.</p><p>It has a second paragraph that is long enough for another line in the window.</p></blockquote>",
        "<hr>",
    ];

    private readonly Document _document = CreateDocument(120);
    private readonly PageRenderer _renderer;

    public ResizedPageTests()
    {
        _renderer = CreateRenderer(_document);
    }

    public void Dispose()
    {
        _renderer.Dispose();
    }

    [Fact]
    public void OnlyBoxesNearTheVisiblePartFollow()
    {
        var page = Render(Width);
        Assert.True(page.IsComplete);
        var visibleArea = ShowPart(page, 0.5f);
        var resizedPage = Render(Width - 50, page);
        Assert.False(resizedPage.IsComplete);
        Assert.False(resizedPage.IsOutdatedIn(visibleArea));
        var body = FindBody(resizedPage);
        var newBoxes = new List<string>();
        foreach (var child in body.Children)
        {
            if (child.Fragment.Size.Width == body.Size.Width && child.Fragment.Node.Source is Element element)
            {
                newBoxes.Add(element.Name.LocalName);
            }
        }

        // Each kind of block is somewhere in the visible part, and most of them are far away.
        var maximumCount = body.Children.Length / 10;
        Assert.True(newBoxes.Count > 0 && newBoxes.Count <= maximumCount, string.Join(", ", newBoxes.CountBy(static name => name)));
    }

    [Fact]
    public void CompletePageIsLikeNewOne()
    {
        var page = Render(Width);
        ShowPart(page, 0.3f);
        foreach (var width in (int[])[Width - 20, Width - 150, Width + 90])
        {
            page = Render(width, page);
            Assert.False(page.IsComplete);
        }

        page = Render(Width + 90);
        Assert.True(page.IsComplete);
        Assert.Equal(DescribeNewPage(Width + 90), PageDescriber.Describe(page.Root));
    }

    [Fact]
    public void WideLinesDoNotLeadToScrollBar()
    {
        var page = Render(Width);
        Assert.Equal(Width, page.Size.Width.ToSingle());
        ShowPart(page, 0.5f);
        Assert.Equal(Width - 100, Render(Width - 100, page).Size.Width.ToSingle());
    }

    [Fact]
    public void SmallPageFollowsAsWhole()
    {
        using var renderer = CreateRenderer(CreateDocument(5));
        var size = CreateSize(Width);
        var page = renderer.Render(size, size, TestContext.Current.CancellationToken);
        var newSize = CreateSize(Width - 50);
        Assert.True(renderer.Render(newSize, newSize, TestContext.Current.CancellationToken, page).IsComplete);
    }

    private static Document CreateDocument(int repetitionCount)
    {
        const string Style = "<!DOCTYPE html><style>body { font: 16px/1.5 Arial; margin: 0 20px } pre { overflow: auto } blockquote { position: relative }</style>";
        var markup = Style + string.Concat(Enumerable.Repeat(string.Concat(Blocks), repetitionCount));
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
    }

    private static PageRenderer CreateRenderer(Document document)
    {
        return new PageRenderer(document, new StyleEnvironment(new MediaEnvironment(), fonts: PageRenderer.CreateMeasurer()));
    }

    private static PhysicalSize CreateSize(int width)
    {
        return new PhysicalSize(LayoutUnit.FromPixels(width), LayoutUnit.FromPixels(Height));
    }

    private RenderedPage Render(int width, RenderedPage? lastPage = null)
    {
        var window = new PhysicalSize(LayoutUnit.FromPixels(width), LayoutUnit.Zero);
        return _renderer.Render(window, CreateSize(width), TestContext.Current.CancellationToken, lastPage);
    }

    // Scrolls to a place between the start of the page, which is zero, and its end, which is one.
    private PhysicalRect ShowPart(RenderedPage page, float place)
    {
        var top = LayoutUnit.FromPixels(float.Round(page.Size.Height.ToSingle() * place));
        var area = new PhysicalRect(new PhysicalOffset(LayoutUnit.Zero, top), CreateSize(page.Root.Size.Width.ToNearestInteger()));
        _renderer.VisibleArea = area;
        return area;
    }

    private string DescribeNewPage(int width)
    {
        using var renderer = CreateRenderer(CreateDocument(120));
        var window = new PhysicalSize(LayoutUnit.FromPixels(width), LayoutUnit.Zero);
        return PageDescriber.Describe(renderer.Render(window, CreateSize(width), TestContext.Current.CancellationToken).Root);
    }

    private static BoxFragment FindBody(RenderedPage page)
    {
        var boxes = new Queue<BoxFragment>([page.Root]);
        while (boxes.TryDequeue(out var box))
        {
            if (box.Node is LayoutBox { IsBody: true })
            {
                return box;
            }

            foreach (var child in box.Children)
            {
                boxes.Enqueue(child.Fragment);
            }
        }

        throw new ArgumentException("The page does not have a body.", nameof(page));
    }
}
