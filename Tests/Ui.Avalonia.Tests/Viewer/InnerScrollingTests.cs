using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Boxes in the message with scroll bars of their own. The box is 200 pixels wide and 100 high, and
// contains three areas with this height. Its scroll bar is 15 pixels wide. The two buttons have a
// length of 18 pixels. The thumb between them is 21 pixels long and can move by 43.
public sealed class InnerScrollingTests
{
    private const string Areas = "<div style='height: 100px; background: red'></div><div style='height: 100px; background: lime'></div>"
        + "<div style='height: 100px; background: blue'></div>";
    private const string Box = $"<div style='width: 200px; height: 100px; overflow: auto'>{Areas}</div>";
    private const string Rest = "<div style='height: 1000px'></div>";
    private const string Message = Box + Rest;

    private static readonly Color Track = Color.FromRgb(0xFC, 0xFC, 0xFC);
    private static readonly Color Thumb = Color.FromRgb(0x8B, 0x8B, 0x8B);
    private static readonly Color HoveredThumb = Color.FromRgb(0x63, 0x63, 0x63);

    // The distance that the user has scrolled the box, which is visible in the colors at its left
    // side
    private static int FindPosition(ViewerWindow window)
    {
        const int Height = 100;
        for (var y = 0; y < Height; y++)
        {
            var color = window.FindPixel(10, y);
            if (color == Colors.Lime)
            {
                return Height - y;
            }

            if (color == Colors.Blue)
            {
                return (2 * Height) - y;
            }
        }

        return 0;
    }

    [Fact]
    public Task WheelMovesBoxBeforeMessage()
    {
        return ViewerWindow.Run(Message, static window =>
        {
            window.MoveMouse(10, 50);
            window.TurnWheel(10, 50, 1);
            Assert.Equal(50, FindPosition(window));
            window.TurnWheel(10, 50, -0.5);
            Assert.Equal(25, FindPosition(window));

            // At the end of the box, the message only moves after a pause or at another place.
            window.TurnWheel(10, 50, 10);
            Assert.Equal(Colors.Blue, window.FindPixel(10, 0));
            window.TurnWheel(10, 50, 1);
            Assert.Equal(0, window.Scroller.Offset.Y);
            window.MoveMouse(10, 90);
            window.TurnWheel(10, 90, 1);
            Assert.Equal(50, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task WheelStaysWithMessage()
    {
        return ViewerWindow.Run("<div style='height: 60px'></div>" + Message, static window =>
        {
            window.MoveMouse(10, 105);
            window.TurnWheel(300, 105, 1);
            Assert.Equal(50, window.Scroller.Offset.Y);

            // The box is now under the mouse, but the message still moves.
            window.TurnWheel(300, 155, 1);
            Assert.Equal(100, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task BehaviorKeepsMessage()
    {
        const string Markup = $"<div style='width: 200px; height: 100px; overflow: auto; overscroll-behavior: contain'>{Areas}</div>{Rest}";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.TurnWheel(10, 50, 10);
            window.MoveMouse(10, 90);
            window.TurnWheel(10, 90, 1);
            Assert.Equal(0, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task ShiftTurnsToTheSide()
    {
        const string Markup = "<div style='width: 100px; height: 60px; overflow: auto'><div style='width: 300px; height: 20px; background: linear-gradient(to right, "
            + "red 100px, lime 100px)'></div></div>";
        return ViewerWindow.Run(Markup, static window =>
        {
            Assert.Equal(Colors.Red, window.FindPixel(60, 10));
            window.TurnWheel(10, 10, 1, KeyModifiers.Shift);
            Assert.Equal(Colors.Lime, window.FindPixel(60, 10));
            Assert.Equal(Colors.Red, window.FindPixel(40, 10));
        });
    }

    [Fact]
    public Task ThumbFollowsMouse()
    {
        return ViewerWindow.Run(Message, static window =>
        {
            Assert.Equal(Thumb, window.FindPixel(192, 28));
            Assert.Equal(Track, window.FindPixel(192, 45));
            window.MoveMouse(192, 28);
            Assert.Equal(HoveredThumb, window.FindPixel(192, 28));
            window.PressMouse(192, 28);
            window.MoveMouse(300, 38);
            Assert.Equal(47, FindPosition(window));

            // The mouse can be further away than the end of the scroll bar.
            window.MoveMouse(300, 180);
            Assert.Equal(Colors.Blue, window.FindPixel(10, 0));
            Assert.Equal(HoveredThumb, window.FindPixel(192, 70));
            window.ReleaseMouse(300, 180);
            Assert.Equal(Thumb, window.FindPixel(192, 70));
            window.MoveMouse(192, 28);
            Assert.Equal(Colors.Blue, window.FindPixel(10, 0));
            Assert.False(window.Viewer.HasSelection);
        });
    }

    [Fact]
    public Task ButtonsAndTrackMoveContent()
    {
        return ViewerWindow.Run(Message, static window =>
        {
            window.Click(192, 95);
            Assert.Equal(40, FindPosition(window));
            window.Click(192, 5);
            Assert.Equal(0, FindPosition(window));

            // The areas beside the thumb move the content by most of the visible part.
            window.Click(192, 75);
            Assert.Equal(88, FindPosition(window));
            window.Click(192, 20);
            Assert.Equal(0, FindPosition(window));

            // With the Shift key, the thumb jumps to the mouse.
            window.Click(192, 48, 1, KeyModifiers.Shift);
            Assert.Equal(93, FindPosition(window));
        });
    }

    [Fact]
    public Task HeldButtonRepeats()
    {
        return ViewerWindow.Run(Message, static async window =>
        {
            window.MoveMouse(192, 95);
            window.PressMouse(192, 95);
            Assert.Equal(40, FindPosition(window));
            await Task.Delay(500, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
            Assert.True(FindPosition(window) > 40);
            window.ReleaseMouse(192, 95);
        });
    }

    [Fact]
    public Task KeysMoveClickedBox()
    {
        return ViewerWindow.Run(Message, static window =>
        {
            window.Click(10, 50);
            window.Press(Key.Down);
            Assert.Equal(40, FindPosition(window));
            window.Press(Key.Up);
            window.Press(Key.PageDown);
            Assert.Equal(88, FindPosition(window));
            window.Press(Key.End);
            Assert.Equal(Colors.Blue, window.FindPixel(10, 0));
            Assert.Equal(0, window.Scroller.Offset.Y);
            window.Press(Key.Down);
            Assert.True(window.Scroller.Offset.Y > 0);
            window.Press(Key.Home);
            window.Click(300, 50);
            window.Press(Key.Down);
            Assert.Equal(Colors.Red, window.FindPixel(10, 60));
        });
    }

    // The box does not contain a link, so the key goes to the box itself.
    [Fact]
    public Task TabKeyFindsBox()
    {
        return ViewerWindow.Run($"<a href=x:1>one</a>{Box}<a href=x:2>two</a>", static window =>
        {
            window.FirstButton.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Tab);
            Assert.Equal("x:1", window.Viewer.FocusedLink);
            window.Press(Key.Tab);
            Assert.Null(window.Viewer.FocusedLink);
            window.Press(Key.Down);
            Assert.Equal(Colors.Lime, window.FindPixel(10, 85));
            window.Press(Key.Enter);
            window.Press(Key.Tab);
            Assert.Equal("x:2", window.Viewer.FocusedLink);
        });
    }

    [Fact]
    public Task FocusedLinkBecomesVisible()
    {
        const string Markup = "<div style='width: 200px; height: 60px; overflow: auto'><div style='height: 200px'></div>"
            + "<a href=x:1 style='display: block; background: lime; height: 20px'></a><div style='height: 200px'></div></div>";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.FirstButton.Focus();
            window.Press(Key.Tab);
            window.Press(Key.Tab);
            Assert.Equal("x:1", window.Viewer.FocusedLink);
            Assert.Equal(Colors.Lime, window.FindPixel(10, 40));
        });
    }

    [Fact]
    public Task MatchBecomesVisible()
    {
        const string Markup = "<div style='width: 200px; height: 60px; overflow: auto'><div style='height: 200px'></div>"
            + "<div style='background: lime; height: 20px; color: transparent; padding-left: 100px'>needle</div><div style='height: 200px'></div></div>";
        return ViewerWindow.Run(Markup, static window =>
        {
            Assert.True(window.Viewer.Find("needle"));
            Assert.Equal(Colors.Lime, window.FindPixel(10, 30));

            // The box still displays the same place after a change of the zoom.
            window.Viewer.Zoom = 2;
            Assert.Equal(Colors.Lime, window.FindPixel(20, 60));
        });
    }

    [Fact]
    public Task LinkLeadsIntoBox()
    {
        const string Markup = "<a href=#t>go</a><div style='width: 200px; height: 60px; overflow: auto'><div style='height: 200px'></div>"
            + "<div id=t style='background: lime; height: 20px'></div><div style='height: 200px'></div></div>";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.Click(5, 10);
            Assert.Equal(Colors.Lime, window.FindPixel(10, 21));
        });
    }

    // The scroll bars do not need a place of their own.
    [Fact]
    public Task ScrollBarsCanCoverContent()
    {
        return ViewerWindow.Run(Message, static window =>
        {
            Assert.Equal(Track, window.FindPixel(187, 50));
            window.Viewer.OverlayScrollBars = true;
            Assert.Equal(Colors.Red, window.FindPixel(187, 50));
            window.TurnWheel(10, 50, 1);
            Assert.Equal(Colors.Lime, window.FindPixel(187, 60));
            window.MoveMouse(192, 90);
            Assert.Equal(Track, window.FindPixel(187, 90));
        });
    }

    [Fact]
    public Task SelectionScrollsBox()
    {
        const string Markup = "<div style='width: 200px; height: 60px; overflow: auto; margin-top: 40px'>one<br>two<br>three<br>four<br>five<br>six<br>seven</div>" + Rest;
        return ViewerWindow.Run(Markup, static async window =>
        {
            window.MoveMouse(2, 50);
            window.PressMouse(2, 50);
            window.MoveMouse(100, 130);
            const int MaximumWaitCount = 100;
            for (var i = 0; i < MaximumWaitCount && !window.Viewer.SelectedText.Contains("seven", StringComparison.Ordinal); i++)
            {
                await Task.Delay(20, TestContext.Current.CancellationToken);
                Dispatcher.UIThread.RunJobs();
                window.MoveMouse(100, 130 + (i % 2));
            }

            window.ReleaseMouse(100, 130);
            Assert.Contains("seven", window.Viewer.SelectedText, StringComparison.Ordinal);
            Assert.Equal(0, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task FingerMovesBox()
    {
        return ViewerWindow.Run(Message, static window =>
        {
            window.Viewer.RaiseEvent(new ScrollGestureEventArgs(1, new Vector(0, 30)));
            Assert.Equal(30, FindPosition(window));

            // At the end of the box, the message only moves with the next gesture.
            window.Viewer.RaiseEvent(new ScrollGestureEventArgs(1, new Vector(0, 300)));
            Assert.Equal(0, window.Scroller.Offset.Y);
            window.Viewer.RaiseEvent(new ScrollGestureEventArgs(2, new Vector(0, 20)));
            Assert.Equal(20, window.Scroller.Offset.Y);
        });
    }

    [Fact]
    public Task AnimationFollowsBox()
    {
        const string Markup = "<style>@keyframes turn { from { background: red } 1%, to { background: lime } }</style>"
            + "<div style='width: 200px; height: 100px; overflow: auto'><div style='position: sticky; top: 0; height: 20px; animation: turn linear; animation-timeline: scroll()'>"
            + "</div><div style='height: 400px'></div></div>";
        return ViewerWindow.Run(Markup, static window =>
        {
            Assert.Equal(Colors.Red, window.FindPixel(10, 10));
            window.TurnWheel(10, 50, 1);
            Assert.Equal(Colors.Lime, window.FindPixel(10, 10));
            window.TurnWheel(10, 50, -1);
            Assert.Equal(Colors.Red, window.FindPixel(10, 10));
        });
    }

    // The content of the box has another height, so the old position is too large.
    [Fact]
    public Task PositionStaysInContent()
    {
        const string Markup = $"<details open style='width: 200px; height: 100px; overflow: auto'><summary style='background: teal; height: 20px'></summary>{Areas}</details>";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.Click(100, 50);
            window.Press(Key.Down);
            window.Press(Key.Up);
            window.Click(100, 10);
            Assert.Equal(Colors.Teal, window.FindPixel(100, 10));
            window.Click(100, 10);
            window.TurnWheel(100, 50, 10);
            Assert.Equal(Colors.Blue, window.FindPixel(100, 0));
        });
    }
}
