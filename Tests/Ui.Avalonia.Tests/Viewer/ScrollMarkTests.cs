using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Scroll buttons and scroll marks. The box is 200 pixels wide and 100 high, and contains four areas
// with this height in different colors. The marks are below it, and the buttons beside it. All of
// them are 20 pixels wide and high.
public sealed class ScrollMarkTests
{
    private const double MarkTop = 110;
    private const double ButtonLeft = 310;
    private const double UpTop = 10;
    private const double DownTop = 50;

    private const string StyleSheet = """
        <style>
        .a { height: 100px }
        .box { width: 200px; height: 100px; overflow: auto; scrollbar-width: none; scroll-marker-group: after }
        .box::scroll-marker-group { display: flex; width: 200px; height: 20px }
        .a::scroll-marker { content: ''; width: 20px; height: 20px; background: silver; outline: none }
        .a::scroll-marker:hover { background: orange }
        .a::scroll-marker:active { background: purple }
        .a::scroll-marker:target-current { background: black }
        .a::scroll-marker:focus-visible { background: teal }
        .box::scroll-button(*) { content: ''; position: absolute; left: 300px; width: 20px; height: 20px; border: none; background: silver; outline: none }
        .box::scroll-button(up) { top: 0 }
        .box::scroll-button(down) { top: 40px }
        .box::scroll-button(*):hover { background: orange }
        .box::scroll-button(*):active { background: purple }
        .box::scroll-button(*):focus-visible { background: teal }
        .box::scroll-button(*):disabled { background: white }
        </style>
        """;

    private const string Areas = "<div class=a style='background: red'><a href='#1'>1</a></div><div class=a style='background: lime'><a href='#2'>2</a></div>"
        + "<div class=a style='background: blue'><a href='#3'>3</a></div><div class=a id=last style='background: yellow'><a href='#4'>4</a></div>";

    private const string Rest = "<div style='height: 1000px'><a href='#last'>link</a></div>";

    private static string CreateMessage(string style = "")
    {
        return $"{StyleSheet}<div class=box style='{style}'>{Areas}</div>{Rest}";
    }

    // Runs a test in which the content jumps to its place.
    private static Task Run(string markup, Action<ViewerWindow> test)
    {
        return ViewerWindow.Run(markup, window =>
        {
            window.Viewer.PlayAnimations = false;
            Dispatcher.UIThread.RunJobs();
            test(window);
        });
    }

    private static Color FindMark(ViewerWindow window, int index)
    {
        return window.FindPixel(FindMarkCenter(index), MarkTop);
    }

    private static double FindMarkCenter(int index)
    {
        const double MarkWidth = 20;
        return (index * MarkWidth) + (MarkWidth / 2);
    }

    // The box displays an area, and its mark is the current one.
    private static void CheckArea(ViewerWindow window, int index)
    {
        Color[] colors = [Colors.Red, Colors.Lime, Colors.Blue, Colors.Yellow];
        Assert.Equal(colors[index], window.FindPixel(100, 1));
        Assert.Equal(colors[index], window.FindPixel(100, 98));
        for (var i = 0; i < colors.Length; i++)
        {
            Assert.Equal(i == index, FindMark(window, i) == Colors.Black || FindMark(window, i) == Colors.Teal);
        }
    }

    // Goes through the message with the Tab key. The result contains the name of each part and the
    // URI of each link.
    private static List<string> FindStops(ViewerWindow window, KeyModifiers modifiers = KeyModifiers.None, double markTop = MarkTop)
    {
        const int MaximumCount = 30;
        var stops = new List<string>();
        for (var i = 0; i < MaximumCount; i++)
        {
            window.Press(Key.Tab, modifiers);
            if (FindFocus(window, markTop) is not { } stop)
            {
                break;
            }

            stops.Add(stop);
        }

        return stops;
    }

    // The part or link with the focus, or null
    private static string? FindFocus(ViewerWindow window, double markTop = MarkTop)
    {
        const int MarkCount = 4;
        if (window.Viewer.FocusedLink is { } link)
        {
            return link;
        }

        for (var i = 0; i < MarkCount; i++)
        {
            if (window.FindPixel(FindMarkCenter(i), markTop) == Colors.Teal)
            {
                return $"mark {i + 1}";
            }
        }

        if (window.FindPixel(ButtonLeft, UpTop) == Colors.Teal)
        {
            return "up";
        }

        return window.FindPixel(ButtonLeft, DownTop) == Colors.Teal
            ? "down"
            : null;
    }

    [Theory]
    [InlineData("")]
    [InlineData("scroll-marker-group: after tabs")]
    [InlineData("scroll-snap-type: y mandatory")]
    public Task ClickOnMarkShowsContent(string style)
    {
        return Run(CreateMessage(style), static window =>
        {
            CheckArea(window, 0);
            window.Click(FindMarkCenter(2), MarkTop);
            CheckArea(window, 2);
            window.Click(FindMarkCenter(1), MarkTop);
            CheckArea(window, 1);
        });
    }

    [Fact]
    public Task MarkHasStatesOfMouse()
    {
        return Run(CreateMessage(), static window =>
        {
            window.MoveMouse(FindMarkCenter(2), MarkTop);
            Assert.Equal(Colors.Orange, FindMark(window, 2));
            Assert.Equal(Colors.Silver, FindMark(window, 1));
            window.PressMouse(FindMarkCenter(2), MarkTop);
            Assert.Equal(Colors.Purple, FindMark(window, 2));

            // A release at another place does not activate the mark.
            window.MoveMouse(FindMarkCenter(3), MarkTop);
            window.ReleaseMouse(FindMarkCenter(3), MarkTop);
            Assert.Equal(Colors.Silver, FindMark(window, 2));
            CheckArea(window, 0);
            window.MoveMouse(10, 50);
            Assert.Equal(Colors.Silver, FindMark(window, 3));
        });
    }

    [Theory]
    [InlineData("", 88)]
    [InlineData("scroll-snap-type: y mandatory", 100)]
    public Task ButtonScrollsByPage(string style, int distance)
    {
        var markup = CreateMessage(style).Replace(".a {", ".a { scroll-snap-align: start;", StringComparison.Ordinal);
        return Run(markup, window =>
        {
            // The content starts at its top, so only one of the buttons has an effect.
            Assert.Equal(Colors.White, window.FindPixel(ButtonLeft, UpTop));
            Assert.Equal(Colors.Silver, window.FindPixel(ButtonLeft, DownTop));
            window.Click(ButtonLeft, UpTop);
            Assert.Equal(Colors.Red, window.FindPixel(100, 98));
            window.Click(ButtonLeft, DownTop);
            var lastRow = 100 - distance;
            var firstColor = lastRow > 0
                ? Colors.Red
                : Colors.Lime;
            Assert.Equal(firstColor, window.FindPixel(100, 1));
            Assert.Equal(Colors.Lime, window.FindPixel(100, lastRow + 1));
            Assert.Equal(Colors.Orange, window.FindPixel(ButtonLeft, DownTop));
            Assert.Equal(Colors.Silver, window.FindPixel(ButtonLeft, UpTop));
            window.Click(ButtonLeft, DownTop);
            window.Click(ButtonLeft, DownTop);
            window.Click(ButtonLeft, DownTop);
            CheckArea(window, 3);
            Assert.Equal(Colors.White, window.FindPixel(ButtonLeft, DownTop));
        });
    }

    // The current mark, the buttons that have an effect, and the content. With tabs, the content of
    // the current one follows its mark directly.
    [Theory]
    [InlineData("scroll-marker-group: after tabs", MarkTop, "mark 1, #1, down, #last")]
    [InlineData("scroll-marker-group: before tabs", 10, "mark 1, #1, down, #last")]
    [InlineData("scroll-marker-group: after", MarkTop, "mark 1, mark 2, mark 3, mark 4, down, #1, #2, #3, #4, #last")]
    [InlineData("scroll-marker-group: after links", MarkTop, "mark 1, mark 2, mark 3, mark 4, down, #1, #2, #3, #4, #last")]
    public Task TabKeyGoesToPartsBeforeContent(string style, double markTop, string expected)
    {
        return Run(CreateMessage(style), window =>
        {
            window.Viewer.Focus();
            var stops = FindStops(window, markTop: markTop);
            Assert.Equal(expected, string.Join(", ", stops));
        });
    }

    [Fact]
    public Task ShiftGoesThroughPartsInTheOtherDirection()
    {
        return Run(CreateMessage("scroll-marker-group: after tabs"), static window =>
        {
            window.LastButton.Focus();
            Assert.Equal("#last, down, #1, mark 1", string.Join(", ", FindStops(window, KeyModifiers.Shift)));
        });
    }

    [Fact]
    public Task ArrowsGoToOtherTabs()
    {
        return Run(CreateMessage("scroll-marker-group: after tabs"), static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            Assert.Equal(Colors.Teal, FindMark(window, 0));
            window.Press(Key.Right);
            CheckArea(window, 1);
            Assert.Equal(Colors.Teal, FindMark(window, 1));
            window.Press(Key.Down);
            CheckArea(window, 2);
            window.Press(Key.Left);
            CheckArea(window, 1);
            window.Press(Key.Up);
            window.Press(Key.Up);

            // The last tab is before the first one.
            CheckArea(window, 3);
            Assert.Equal(Colors.Teal, FindMark(window, 3));

            // The Tab key goes on to the content of this tab.
            window.Press(Key.Tab);
            Assert.Equal("#4", window.Viewer.FocusedLink);
            Assert.Equal(Colors.Black, FindMark(window, 3));
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.Equal(Colors.Teal, FindMark(window, 3));
        });
    }

    // Like a link in the message, the mark moves the user to its content.
    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Space)]
    public Task KeyActivatesMark(Key key)
    {
        return Run(CreateMessage(), window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Tab);
            window.Press(Key.Tab);
            Assert.Equal("mark 3", FindFocus(window));
            window.Press(key);
            CheckArea(window, 2);
            Assert.Null(FindFocus(window));
            window.Press(Key.Tab);
            Assert.Equal("#3", FindFocus(window));
        });
    }

    // At the end, the button does not have an effect anymore and loses the focus, but the Tab key
    // still continues there.
    [Fact]
    public Task DisabledButtonLosesFocus()
    {
        return Run(CreateMessage(), static window =>
        {
            window.Viewer.Focus();
            for (var i = 0; i < 5; i++)
            {
                window.Press(Key.Tab);
            }

            Assert.Equal("down", FindFocus(window));
            window.Press(Key.Enter);
            Assert.Equal("down", FindFocus(window));
            window.Press(Key.Space);
            window.Press(Key.Enter);
            window.Press(Key.Enter);
            CheckArea(window, 3);
            Assert.Null(FindFocus(window));
            window.Press(Key.Tab, KeyModifiers.Shift);
            Assert.Equal("up", FindFocus(window));
        });
    }

    // A mark stays the current one until the user scrolls, even if its content cannot move to the
    // start of the box.
    [Fact]
    public Task ActivatedMarkStaysUntilUserScrolls()
    {
        var markup = CreateMessage().Replace("height: 100px; overflow", "height: 350px; overflow", StringComparison.Ordinal);
        return Run(markup, static window =>
        {
            const double Top = 360;
            window.Scroller.Offset = new Vector(0, 200);
            Dispatcher.UIThread.RunJobs();
            window.Click(FindMarkCenter(1), Top);
            Assert.Equal(Colors.Black, window.FindPixel(FindMarkCenter(1), Top));
            window.Click(FindMarkCenter(2), Top);
            Assert.Equal(Colors.Black, window.FindPixel(FindMarkCenter(2), Top));
            window.TurnWheel(100, 300, -1);
            window.MoveMouse(300, 300);
            Assert.Equal(Colors.Black, window.FindPixel(FindMarkCenter(0), Top));
        });
    }

    [Fact]
    public Task LinkChangesCurrentMark()
    {
        return Run(CreateMessage(), static window =>
        {
            window.Click(10, 130);
            window.Scroller.Offset = default;
            Dispatcher.UIThread.RunJobs();
            CheckArea(window, 3);
        });
    }

    // The marks and buttons of the page itself scroll the container around the message.
    [Fact]
    public Task PartsOfPageScrollContainer()
    {
        const string Markup = """
            <style>
            html { scroll-marker-group: before }
            html::scroll-marker-group { position: fixed; display: flex; left: 200px; top: 0; width: 100px; height: 20px }
            html::scroll-button(down) { content: ''; position: fixed; left: 400px; top: 0; width: 20px; height: 20px; border: none; background: lime }
            .a { height: 400px }
            .a::scroll-marker { content: ''; width: 20px; height: 20px; background: silver }
            .a::scroll-marker:target-current { background: black }
            </style>
            <div class=a></div><div class=a></div><div class=a></div>
            """;
        return Run(Markup, static window =>
        {
            Assert.Equal(Colors.Black, window.FindPixel(210, 10));
            window.Click(230, 10);
            Assert.Equal(400, window.Scroller.Offset.Y);
            Assert.Equal(Colors.Black, window.FindPixel(230, 410));
            window.Click(410, 410);
            var expected = 400 + (window.Scroller.Viewport.Height * 0.875);
            Assert.Equal(expected, window.Scroller.Offset.Y, 1.0);
        });
    }

    // The mark already shows where the movement ends.
    [Fact]
    public Task MarkShowsEndOfSmoothMovement()
    {
        return ViewerWindow.Run(CreateMessage("scroll-behavior: smooth"), static async window =>
        {
            var clock = new ManualClock();
            window.Viewer.Controller.Clock = clock;
            window.Click(FindMarkCenter(3), MarkTop);
            Assert.Equal(Colors.Black, FindMark(window, 3));
            Assert.Equal(Colors.Red, window.FindPixel(100, 1));
            clock.Advance(TimeSpan.FromSeconds(1));
            const int MaximumWaitCount = 200;
            const int WaitTime = 10;
            for (var i = 0; i < MaximumWaitCount && window.FindPixel(100, 1) != Colors.Yellow; i++)
            {
                Assert.Equal(Colors.Black, FindMark(window, 3));
                await Task.Delay(WaitTime, TestContext.Current.CancellationToken);
            }

            CheckArea(window, 3);
        });
    }
}
