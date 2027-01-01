using System;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Boxes whose content stops at certain areas. The box is 200 pixels wide and 100 high, and contains
// four areas with this height in different colors.
public sealed class SnappingTests
{
    private const string Areas = "<div class=a style='background: red'></div><div class=a style='background: lime'></div><div class=a style='background: blue'></div>"
        + "<div class=a id=last style='background: yellow'></div>";
    private const string StyleSheet = "<style>.a { height: 100px; scroll-snap-align: start } .box { width: 200px; height: 100px; overflow: auto; scrollbar-width: none }</style>";
    private const string Rest = "<div style='height: 1000px'></div>";

    private static string CreateMessage(string style, string end = "")
    {
        return $"{StyleSheet}<div class=box style='{style}'>{Areas}{end}</div>{Rest}";
    }

    // Runs a test in which the content jumps to its place.
    private static Task Run(string markup, Func<ViewerWindow, Task> test)
    {
        return ViewerWindow.Run(markup, async window =>
        {
            window.Viewer.PlayAnimations = false;
            Dispatcher.UIThread.RunJobs();
            await test(window);
        });
    }

    private static Task Run(string markup, Action<ViewerWindow> test)
    {
        return Run(markup, window =>
        {
            test(window);
            return Task.CompletedTask;
        });
    }

    // Whether the whole box displays one area.
    private static void CheckArea(ViewerWindow window, Color color)
    {
        Assert.Equal(color, window.FindPixel(10, 1));
        Assert.Equal(color, window.FindPixel(10, 98));
    }

    private static async Task WaitFor(ViewerWindow window, Color color)
    {
        const int MaximumWaitCount = 200;
        const int WaitTime = 10;
        for (var i = 0; i < MaximumWaitCount && (window.FindPixel(10, 1) != color || window.FindPixel(10, 98) != color); i++)
        {
            await Task.Delay(WaitTime, TestContext.Current.CancellationToken);
        }

        CheckArea(window, color);
    }

    [Theory]
    [InlineData(Key.Down)]
    [InlineData(Key.PageDown)]
    [InlineData(Key.Space)]
    public Task KeyMovesToNextArea(Key key)
    {
        return Run(CreateMessage("scroll-snap-type: y mandatory"), window =>
        {
            window.Click(10, 50);
            window.Press(key);
            CheckArea(window, Colors.Lime);
            window.Press(key);
            CheckArea(window, Colors.Blue);
            window.Press(Key.Up);
            CheckArea(window, Colors.Lime);
            window.Press(Key.End);
            CheckArea(window, Colors.Yellow);
            window.Press(Key.Home);
            CheckArea(window, Colors.Red);
        });
    }

    // One step of the wheel moves the content by 50 pixels, and afterward it moves on in the same
    // direction.
    [Fact]
    public Task WheelEndsAtArea()
    {
        return Run(CreateMessage("scroll-snap-type: y mandatory"), static async window =>
        {
            window.TurnWheel(10, 50, 1);
            Assert.Equal(Colors.Red, window.FindPixel(10, 10));
            Assert.Equal(Colors.Lime, window.FindPixel(10, 90));
            await WaitFor(window, Colors.Lime);
        });
    }

    // A place that is not close does not attract the content.
    [Fact]
    public Task ProximityOnlyIncludesCloseAreas()
    {
        return Run(CreateMessage("scroll-snap-type: y proximity"), static window =>
        {
            window.Click(10, 50);
            window.Press(Key.Down);
            Assert.Equal(Colors.Red, window.FindPixel(10, 58));
            Assert.Equal(Colors.Lime, window.FindPixel(10, 62));
            window.Press(Key.PageDown);
            CheckArea(window, Colors.Lime);
        });
    }

    [Fact]
    public Task ThumbEndsAtArea()
    {
        const string Markup = "scroll-snap-type: y mandatory; scrollbar-width: auto";
        return Run(CreateMessage(Markup), static window =>
        {
            window.PressMouse(192, 25);
            window.MoveMouse(192, 40);
            Assert.NotEqual(window.FindPixel(10, 1), window.FindPixel(10, 98));
            window.ReleaseMouse(192, 40);
            CheckArea(window, Colors.Lime);
        });
    }

    [Fact]
    public Task ContentMovesSmoothly()
    {
        return ViewerWindow.Run(CreateMessage("scroll-snap-type: y mandatory"), static async window =>
        {
            window.Click(10, 50);
            window.Press(Key.Down);
            Assert.Equal(Colors.Red, window.FindPixel(10, 1));

            // The next key starts from the end of the movement.
            window.Press(Key.Down);
            await WaitFor(window, Colors.Blue);
        });
    }

    // The content follows the area after a change of the message, and it starts at an area.
    [Fact]
    public Task ContentStaysAtArea()
    {
        return Run(CreateMessage("scroll-snap-type: y mandatory; line-height: 10px"), static window =>
        {
            window.Click(10, 50);
            window.Press(Key.Down);
            var area = window.Viewer.Document!.QuerySelector(".a")!;
            area.SetAttribute("style", "background: red; height: 170px");
            window.Viewer.ReloadResources();
            CheckArea(window, Colors.Lime);
        });
    }

    [Theory]
    [InlineData("scroll-initial-target: nearest", 1, 98)]
    [InlineData("scroll-initial-target: nearest; scroll-snap-align: none; height: 40px", 61, 98)]
    public Task BoxStartsWithTarget(string style, int first, int last)
    {
        var markup = $"{StyleSheet}<div class=box><div class=a></div><div class=a></div><div class=a style='{style}; background: lime'></div></div>";
        return ViewerWindow.Run(markup, window =>
        {
            Assert.Equal(Colors.Lime, window.FindPixel(10, first));
            Assert.Equal(Colors.Lime, window.FindPixel(10, last));
            window.TurnWheel(10, 50, -5);
            Assert.NotEqual(Colors.Lime, window.FindPixel(10, last));
        });
    }

    [Theory]
    [InlineData("", "", 100)]
    [InlineData("scroll-padding-top: 20px", "", 80)]
    [InlineData("", "scroll-margin-top: 10px", 90)]
    [InlineData("scroll-padding-top: 20px", "scroll-margin-top: 10px", 70)]
    public Task LinkLeavesRoomBeforeTarget(string boxStyle, string targetStyle, int position)
    {
        var markup = $"<style>#target {{ {targetStyle}; height: 50px; background: lime }}</style><a href='#target' style='display: block; height: 20px'>go</a>"
            + $"<div style='{boxStyle}; height: 100px; width: 200px; overflow: hidden'><div style='height: 100px; background: red'></div><div id=target></div>"
            + $"<div style='height: 300px'></div></div>";
        return ViewerWindow.Run(markup, window =>
        {
            window.Click(5, 10);
            var start = 20 + 100 - position;
            Assert.Equal(Colors.Lime, window.FindPixel(100, start + 1));
            if (start > 20)
            {
                Assert.Equal(Colors.Red, window.FindPixel(100, start - 1));
            }
        });
    }

    // A style can depend on the direction of the wheel and of most keys, but not on that of a jump
    // to the end.
    [Fact]
    public Task StyleDependsOnDirection()
    {
        const string Markup = "<style>#box { container-type: scroll-state; height: 100px; width: 200px; overflow: auto; scrollbar-width: none } #i { height: 400px; background: red } "
            + "@container scroll-state(scrolled: bottom) { #i { background: lime } } @container scroll-state(scrolled: top) { #i { background: blue } }</style><div id=box><div id=i></div></div>";
        return Run(Markup, static window =>
        {
            window.Click(10, 50);
            window.Press(Key.End);
            CheckArea(window, Colors.Red);
            window.TurnWheel(10, 50, -1);
            CheckArea(window, Colors.Blue);
            window.Press(Key.Home);
            CheckArea(window, Colors.Blue);
            window.Press(Key.Down);
            CheckArea(window, Colors.Lime);
        });
    }

    // The root element stands for the container around the viewer.
    [Fact]
    public Task StyleDependsOnDirectionOfWindow()
    {
        const string Markup = "<style>html { container-type: scroll-state } #bar { position: fixed; top: 0; right: 0; width: 100px; height: 20px; background: red } "
            + "@container scroll-state(scrolled: bottom) { #bar { background: lime } } @container scroll-state(scrolled: top) { #bar { background: blue } }</style>"
            + $"<a href='#target' style='display: block'>go</a><div id=bar></div><div style='height: 500px'></div><div id=target>target</div>{Rest}";
        return Run(Markup, static window =>
        {
            CheckBar(window, Colors.Red);
            window.Click(5, 10);
            Assert.Equal(520, window.Scroller.Offset.Y);
            CheckBar(window, Colors.Red);
            window.TurnWheel(10, 550, 1);
            CheckBar(window, Colors.Lime);
            window.TurnWheel(10, 600, -1);
            CheckBar(window, Colors.Blue);
        });

        static void CheckBar(ViewerWindow window, Color color)
        {
            Assert.Equal(color, window.FindPixel(window.Viewer.Bounds.Width - 50, window.Scroller.Offset.Y + 10));
        }
    }

    // The style of the root element applies to the container around the viewer.
    [Fact]
    public Task LinkLeavesRoomInWindow()
    {
        const string Markup = "<style>html { scroll-padding-top: 30px }</style><a href='#target' style='display: block'>go</a><div style='height: 500px'></div>"
            + $"<div id=target style='scroll-margin-top: 5px'>target</div>{Rest}";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.Click(5, 10);
            Assert.Equal(520 - 35, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task StyleMakesLinksSmooth()
    {
        const string Markup = $"<style>html {{ scroll-behavior: smooth }}</style><a href='#target' style='display: block'>go</a><div style='height: 500px'></div><div id=target>target</div>{Rest}";
        return ViewerWindow.Run(Markup, static async window =>
        {
            window.Click(5, 10);
            Assert.True(window.Scroller.Offset.Y < 520);
            const int MaximumWaitCount = 200;
            for (var i = 0; i < MaximumWaitCount && window.Scroller.Offset.Y < 520; i++)
            {
                await Task.Delay(10, TestContext.Current.CancellationToken);
                ViewerWindow.DrawFrame();
            }

            Assert.Equal(520, window.Scroller.Offset.Y);
        });
    }
}
