using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Animations that follow the scroll position of the container around the viewer
public sealed class ScrollAnimationTests
{
    // The bar covers the whole message, so its color is visible at every scroll position.
    private const string Bar = """
        <style>
        @keyframes color { from { background: rgb(255, 0, 0); } to { background: rgb(0, 0, 255); } }
        #long { height: 2000px; }
        #bar { height: 2000px; margin-bottom: -2000px; animation: color steps(2, jump-none); animation-timeline: scroll(); }
        </style>
        <div id=bar></div><div id=long></div>
        """;

    private static readonly Color Red = Color.FromRgb(0xFF, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, 0xFF);

    [Fact]
    public Task ScrollingMovesAnimation()
    {
        return ViewerWindow.Run(Bar, static window =>
        {
            Assert.Equal(Red, FindVisibleColor(window));
            ScrollTo(window, 500);
            Assert.Equal(Red, FindVisibleColor(window));
            ScrollTo(window, 1500);
            Assert.Equal(Blue, FindVisibleColor(window));
            ScrollTo(window, 0);
            Assert.Equal(Red, FindVisibleColor(window));
        });
    }

    [Fact]
    public Task HostCanSwitchAnimationsOff()
    {
        return ViewerWindow.Run(Bar, static window =>
        {
            window.Viewer.PlayAnimations = false;
            ScrollTo(window, 1500);
            Assert.Equal(Red, FindVisibleColor(window));
            window.Viewer.PlayAnimations = true;
            Assert.Equal(Blue, FindVisibleColor(window));
        });
    }

    // The control sees the correct part of a page that is larger than usual.
    [Fact]
    public Task ZoomChangesVisibleArea()
    {
        const double Zoom = 2;
        return ViewerWindow.Run(Bar, static window =>
        {
            window.Viewer.Zoom = Zoom;
            Dispatcher.UIThread.RunJobs();
            ScrollTo(window, 1500);
            Assert.Equal(Red, FindVisibleColor(window));
            ScrollTo(window, 3000);
            Assert.Equal(Blue, FindVisibleColor(window));
        });
    }

    // The height above the visible part changes, but a correction of the scroll position would move
    // the animation again.
    [Fact]
    public Task AnimationDoesNotChangeScrollPosition()
    {
        const string Markup = """
            <style>
            @keyframes grow { from { height: 0; } to { height: 300px; } }
            #top { animation: grow linear; animation-timeline: scroll(); }
            #long { height: 2000px; }
            </style>
            <div id=top></div><div id=long></div>
            """;
        const double Position = 700;
        return ViewerWindow.Run(Markup, static async window =>
        {
            ScrollTo(window, Position);
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed < TimeSpan.FromSeconds(1))
            {
                window.FindPixel(0, window.Scroller.Offset.Y);
                await Task.Delay(1, TestContext.Current.CancellationToken);
            }

            Assert.Equal(Position, window.Scroller.Offset.Y);

            // About a third of the way is behind the user: 700 / (2000 + height - window).
            Assert.InRange(window.Viewer.Bounds.Height, 2080, 2150);
            var updateCount = 0;
            window.Viewer.LayoutUpdated += (_, _) => updateCount++;
            for (var i = 0; i < 20; i++)
            {
                window.FindPixel(0, window.Scroller.Offset.Y);
                await Task.Delay(1, TestContext.Current.CancellationToken);
            }

            Assert.True(updateCount <= 1, $"There were {updateCount} layouts.");
        });
    }

    private static Color FindVisibleColor(ViewerWindow window)
    {
        const double Distance = 10;
        Dispatcher.UIThread.RunJobs();
        return window.FindPixel(Distance, window.Scroller.Offset.Y + Distance);
    }

    private static void ScrollTo(ViewerWindow window, double position)
    {
        window.Scroller.Offset = new Vector(0, position);
        Dispatcher.UIThread.RunJobs();
    }
}
