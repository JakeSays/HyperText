using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using HyperText.Ui.Avalonia.Viewer;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Several messages in one long list. The list only moves up and down, and each message has a
// container that only moves to the side.
public sealed class NestedScrollerTests
{
    private const double WindowWidth = 400;
    private const double WindowHeight = 300;
    private const string Style = "<!DOCTYPE html><style>body { margin: 0; font-size: 14px; line-height: 20px }</style>";

    [Fact]
    public Task KeysMoveTheRightContainer()
    {
        return Run("<div style='width: 900px; height: 700px'>text</div>", (window, list, side, viewer) =>
        {
            viewer.Focus();
            Press(window, Key.PageDown);
            Assert.True(list.Offset.Y > 100);
            Assert.Equal(0, side.Offset.X);
            Press(window, Key.Right);
            Assert.True(side.Offset.X > 0);
            Assert.Equal(900, viewer.Bounds.Width);
            Press(window, Key.Home);
            Assert.Equal(0, list.Offset.Y);
        });
    }

    [Fact]
    public Task LinksMoveBothContainers()
    {
        const string Markup = "<a href='#place'>go</a><div style='height: 900px'></div><p id=place style='margin: 0'>place</p>"
            + "<div style='height: 900px'></div><a href='https://example.com' style='margin-left: 700px; display: block; width: 90px'>far</a>";
        return Run(Markup, (window, list, side, viewer) =>
        {
            var top = viewer.TranslatePoint(default, list)!.Value.Y;
            window.MouseDown(viewer.TranslatePoint(new Point(5, 10), window)!.Value, MouseButton.Left);
            window.MouseUp(viewer.TranslatePoint(new Point(5, 10), window)!.Value, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(top + 920, list.Offset.Y);
            Press(window, Key.Tab);
            Assert.Equal("https://example.com/", viewer.FocusedLink);
            Assert.True(side.Offset.X >= 390, $"{side.Offset}");
            Assert.True(list.Offset.Y > 1500, $"{list.Offset}");
        });
    }

    // The unit "vh" and the rules for the height of a window refer to the whole list, whatever part
    // of the message is visible.
    [Fact]
    public Task WindowHeightIsThatOfTheList()
    {
        return Run("<div style='height: 200vh; background: red'></div>", (_, list, _, viewer) =>
        {
            Assert.Equal(2 * list.Viewport.Height, viewer.Bounds.Height);
            list.Offset = new Vector(0, 150);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2 * list.Viewport.Height, viewer.Bounds.Height);
            list.Offset = new Vector(0, list.ScrollBarMaximum.Y);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2 * list.Viewport.Height, viewer.Bounds.Height);
        });
    }

    [Fact]
    public Task DraggingOutsideMovesTheList()
    {
        var lines = string.Concat(Enumerable.Range(0, 60).Select(number => $"<div style='width: 900px'>Line {number}</div>"));
        return Run(lines, async (window, list, side, viewer) =>
        {
            window.MouseDown(viewer.TranslatePoint(new Point(2, 10), window)!.Value, MouseButton.Left);
            window.MouseMove(new Point(WindowWidth + 60, WindowHeight + 60));
            await WaitFor(() => list.Offset.Y > 400 && side.Offset.X > 100);
            window.MouseUp(new Point(WindowWidth + 60, WindowHeight + 60), MouseButton.Left);
            Assert.StartsWith("Line 0", viewer.SelectedText, StringComparison.Ordinal);
            Assert.Contains("Line 25", viewer.SelectedText, StringComparison.Ordinal);
        });
    }

    private static Task Run(string markup, Action<Window, ScrollViewer, ScrollViewer, HtmlViewer> test)
    {
        return Run(markup, (window, list, side, viewer) =>
        {
            test(window, list, side, viewer);
            return Task.CompletedTask;
        });
    }

    private static Task Run(string markup, Func<Window, ScrollViewer, ScrollViewer, HtmlViewer, Task> test)
    {
        return TestApplication.Run(async () =>
        {
            var viewer = new HtmlViewer();
            var side = new ScrollViewer
            {
                Content = viewer,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            };
            var messages = new StackPanel { Children = { new Border { Height = 50 }, side, new Border { Height = 400 } } };
            var list = new ScrollViewer { Content = messages };
            var window = new Window { Width = WindowWidth, Height = WindowHeight, Content = list };
            window.Show();
            await viewer.Load(Style + markup);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(list, viewer.GetVisualAncestors().OfType<ScrollViewer>().Last());
            await test(window, list, side, viewer);
            window.Close();
        });
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        Assert.True(condition());
    }

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }
}
