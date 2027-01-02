using System;
using System.Linq;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Parsing;
using HyperText.Style.Selectors;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Tests.Hosting;
using HyperText.Ui.Common.Viewer;
using Xunit;

namespace HyperText.Ui.Common.Tests.Viewer;

// While the user drags the edge of the window, a large page only gets new lines near the visible
// part. The others follow after a short pause.
public sealed class ResizingTests
{
    private const double StartWidth = 500;
    private const double EndWidth = 320;
    private const double StepWidth = 20;

    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(250);

    private static readonly string Paragraphs = string.Concat(Enumerable.Range(1, 900).Select(static number =>
        $"<p id=p{number}>Paragraph {number} has so many words that it needs another line if the window becomes narrower, and one more in a very narrow window.</p>"));

    [Fact]
    public Task DistantLinesFollowAfterPause()
    {
        return TestWindows.RunViewer(Paragraphs, async window =>
        {
            Drag(window);
            Assert.Equal(EndWidth, window.Host.Size.Width);
            Assert.Equal(EndWidth, FindPlace(window, 1).Width);
            Assert.Equal(StartWidth, FindPlace(window, 900).Width);
            window.Host.Advance(Pause - TimeSpan.FromMilliseconds(1));
            Assert.Equal(StartWidth, FindPlace(window, 900).Width);
            window.Host.Advance(TimeSpan.FromMilliseconds(1));
            Assert.Equal(EndWidth, FindPlace(window, 900).Width);
            await CheckLikeNewPage(window);
        });
    }

    [Fact]
    public Task TextStaysInPlace()
    {
        return TestWindows.RunViewer(Paragraphs, static window =>
        {
            const int Number = 450;
            window.ScrollTo(FindPlace(window, Number).Top);
            for (var width = StartWidth - StepWidth; width >= EndWidth; width -= StepWidth)
            {
                window.ChangeWidth(width);
                Assert.Equal(width, FindPlace(window, Number).Width);
                Assert.Equal(window.Scroller.Position.Y, FindPlace(window, Number).Top, 1d);
            }

            var previousPosition = window.Scroller.Position.Y;
            window.Host.Advance(Pause);
            Assert.True(window.Scroller.Position.Y > previousPosition, "The lines above the visible part are still those for the wide window.");
            Assert.Equal(window.Scroller.Position.Y, FindPlace(window, Number).Top, 1d);
        });
    }

    [Fact]
    public Task ScrollingShowsNewLines()
    {
        return TestWindows.RunViewer(Paragraphs, static window =>
        {
            const int Number = 700;
            Drag(window);
            Assert.Equal(StartWidth, FindPlace(window, Number).Width);
            window.ScrollTo(FindPlace(window, Number).Top);
            Assert.Equal(EndWidth, FindPlace(window, Number).Width);
            Assert.Equal(window.Scroller.Position.Y, FindPlace(window, Number).Top, 1d);
            Assert.Equal(StartWidth, FindPlace(window, 100).Width);
        });
    }

    [Fact]
    public Task ChangeOfDocumentIsVisibleAtOnce()
    {
        return TestWindows.RunViewer(Paragraphs, async window =>
        {
            Drag(window);
            var height = FindPlace(window, 2).Height;
            FindElement(window, 2).AppendChild(window.Controller.Document!.CreateText(string.Concat(Enumerable.Repeat(" more words", 20))));
            FindElement(window, 800).Remove();
            await window.Settle();
            Assert.True(FindPlace(window, 2).Height > height);
            window.Host.Advance(Pause);
            await CheckLikeNewPage(window);
        });
    }

    [Fact]
    public Task SmallPageFollowsAtOnce()
    {
        return TestWindows.RunViewer("<p>one</p><div style='height: 5000px'></div><p id=p1>last</p>", static window =>
        {
            Drag(window);
            Assert.Equal(EndWidth, FindPlace(window, 1).Width);
        });
    }

    private static void Drag(MemoryWindow<ViewerController> window)
    {
        for (var width = StartWidth - StepWidth; width >= EndWidth; width -= StepWidth)
        {
            window.ChangeWidth(width);
        }
    }

    private static Element FindElement(MemoryWindow<ViewerController> window, int number)
    {
        return window.Controller.Document!.QuerySelector($"#p{number}")!;
    }

    private static ViewRect FindPlace(MemoryWindow<ViewerController> window, int number)
    {
        return window.Controller.FindBounds(FindElement(window, number))!.Value;
    }

    // The same document in a new layout has the same height.
    private static async Task CheckLikeNewPage(MemoryWindow<ViewerController> window)
    {
        var size = window.Host.Size;
        await window.Controller.Load("<!DOCTYPE html>" + window.Controller.Document!.DocumentElement!.OuterHtml);
        await window.Settle();
        Assert.Equal(size.Height, window.Host.Size.Height);
    }
}
