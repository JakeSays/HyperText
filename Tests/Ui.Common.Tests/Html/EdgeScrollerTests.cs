using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Tests.Hosting;
using Xunit;

namespace HyperText.Ui.Common.Tests.Html;

// Scrolling while the user drags something near the edge of a container
public sealed class EdgeScrollerTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(30);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ContentHasItsNewPlaceDuringEvent(bool isDelayed)
    {
        return TestWindows.RunViewer("<div style='height: 340px'></div>", window =>
        {
            window.Scroller.IsDelayed = isDelayed;
            var places = new List<double>();
            var scroller = new EdgeScroller(window.Host);
            scroller.Scrolled += () => places.Add(window.Scroller.ConvertToControl(default)!.Value.Y);

            // The point is 14 pixels inside the edge area.
            scroller.Update(window.Scroller, new(100, 290));
            window.Host.Advance(4 * Interval);
            Assert.Equal([14, 28, 40], places);
            scroller.Update(window.Scroller, new(100, 20));
            window.Host.Advance(Interval);
            Assert.Equal([14, 28, 40, 36], places);
            scroller.Update(window.Scroller, new(100, 150));
            window.Host.Advance(Interval);
            scroller.Update(window.Scroller, new(100, 20));
            scroller.Stop();
            window.Host.Advance(Interval);
            Assert.Equal(4, places.Count);
        });
    }
}
