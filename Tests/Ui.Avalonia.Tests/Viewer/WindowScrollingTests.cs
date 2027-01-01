using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Boxes that stay at their place in the window while the container around the viewer scrolls the
// message
public sealed class WindowScrollingTests
{
    private const string Rest = "<div style='height: 1000px'></div>";

    [Fact]
    public Task FixedBoxStaysInWindow()
    {
        const string Markup = $"<div style='position: fixed; left: 0; top: 20px; width: 50px; height: 20px; background: red'></div>{Rest}";
        return ViewerWindow.Run(Markup, static window =>
        {
            Assert.Equal(Colors.Red, window.FindPixel(10, 30));
            ScrollTo(window, 300);
            Assert.Equal(Colors.Red, window.FindPixel(10, 330));
            Assert.NotEqual(Colors.Red, window.FindPixel(10, 350));
        });
    }

    [Fact]
    public Task StickyBoxStaysInWindow()
    {
        const string Markup = $"<div style='height: 100px'></div><div style='position: sticky; top: 0; width: 50px; height: 20px; background: red'></div>{Rest}";
        return ViewerWindow.Run(Markup, static window =>
        {
            ScrollTo(window, 50);
            Assert.Equal(Colors.Red, window.FindPixel(10, 110));
            ScrollTo(window, 300);
            Assert.Equal(Colors.Red, window.FindPixel(10, 310));
        });
    }

    // The mouse finds a link where the user sees it.
    [Fact]
    public Task LinkInFixedBoxReceivesMouse()
    {
        const string Markup = $"<a href=x:1 style='position: fixed; left: 0; top: 0; width: 50px; height: 20px'>go</a>{Rest}";
        return ViewerWindow.Run(Markup, static window =>
        {
            ScrollTo(window, 300);
            window.MoveMouse(10, 310);
            Assert.Equal("x:1", window.Viewer.HoveredLink);
            window.MoveMouse(10, 340);
            Assert.Null(window.Viewer.HoveredLink);
        });
    }

    // All other messages keep their layout while the user scrolls.
    [Fact]
    public Task OtherMessagesStayTheSame()
    {
        return ViewerWindow.Run($"<div style='width: 50px; height: 20px; background: red'></div>{Rest}", static window =>
        {
            ScrollTo(window, 10);
            Assert.True(window.Viewer.IsMeasureValid);
            Assert.Equal(Colors.Red, window.FindPixel(10, 15));
        });
    }

    private static void ScrollTo(ViewerWindow window, double top)
    {
        window.Scroller.Offset = new Vector(0, top);
        Dispatcher.UIThread.RunJobs();
    }
}
