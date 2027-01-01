using System;
using System.Linq;
using System.Threading.Tasks;
using HyperText.Dom.Elements;
using HyperText.Style.Selectors;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Tests.Hosting;
using Xunit;

namespace HyperText.Ui.Common.Tests.Viewer;

// In some toolkits, a container only moves with the next layout. The result has to be the same as
// with a container that moves at once.
public sealed class DelayedScrollingTests
{
    private static readonly string Lines = string.Concat(Enumerable.Range(1, 60).Select(static number => $"<p id=l{number}>line {number}</p>"));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task DraggingAtEdgeScrolls(bool isDelayed)
    {
        return TestWindows.RunViewer(Lines, window =>
        {
            const int StepCount = 10;
            window.Scroller.IsDelayed = isDelayed;
            window.PressMouse(1, 10);
            window.MoveMouse(1, 320, PointerButtons.Left);
            var start = window.Scroller.Position.Y;
            window.Host.Advance(TimeSpan.FromMilliseconds(30 * StepCount));
            var end = window.Scroller.Position.Y;
            Assert.True(end >= start + StepCount, $"The container has only moved from {start} to {end}.");

            // The selection ends at the lower edge of the container.
            var lastLine = (int)((end + 300) / 20);
            Assert.EndsWith($"line {lastLine}", window.Controller.SelectedText.TrimEnd(), StringComparison.Ordinal);
            window.ReleaseMouse(1, 320);
            window.Host.Advance(TimeSpan.FromSeconds(1));
            Assert.Equal(end, window.Scroller.Position.Y);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task TextStaysInPlace(bool isDelayed)
    {
        return TestWindows.RunViewer(Lines, async window =>
        {
            window.Scroller.IsDelayed = isDelayed;
            window.Scroller.MoveTo(new(0, 400));
            window.Host.RequestLayout();
            await window.Settle();
            Assert.Equal(400, window.Scroller.Position.Y);
            var line = (HtmlElement)window.Controller.Document!.QuerySelector("#l5")!;
            line.SetAttribute("style", "height: 90px");
            await window.Settle();
            Assert.Equal(470, window.Scroller.Position.Y);

            // The end of the document is also the end of the container.
            line.SetAttribute("style", "display: none");
            await window.Settle();
            Assert.Equal(380, window.Scroller.Position.Y);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task LinkMovesToElement(bool isDelayed)
    {
        return TestWindows.RunViewer($"<p><a href='#l30'>Go</a></p>{Lines}", async window =>
        {
            window.Scroller.IsDelayed = isDelayed;
            window.Click(5, 10);
            await window.Settle();
            Assert.Equal(600, window.Scroller.Position.Y);
        });
    }
}
