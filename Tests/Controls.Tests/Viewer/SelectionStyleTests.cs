using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using Xunit;

namespace HyperText.Controls.Tests.Viewer;

// The look of the selection, and content that the user can only select as a whole
public sealed class SelectionStyleTests
{
    private const string Colors = "::selection { background: #00f; color: #f00 }";

    // A thick black line goes through the text, which consists of spaces.
    private const string LineStyle = "text-decoration: line-through 6px black";

    private static readonly Color Red = Color.FromRgb(byte.MaxValue, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, byte.MaxValue);
    private static readonly string Spaces = string.Concat(Enumerable.Repeat("&nbsp;", 20));

    [Theory]
    [InlineData("::selection { background: #00f }", "<p>{0}</p>")]
    [InlineData("div::selection { background: #00f }", "<div><p>{0}</p></div>")]
    [InlineData("div::selection { background: #00f } p::selection { color: #0f0 }", "<div><p>{0}</p></div>")]
    [InlineData("::selection { background: #0f0 } p::selection { background: #00f }", "<p>{0}</p>")]
    [InlineData("::selection { color: #00f; background: currentcolor }", "<p>{0}</p>")]
    public Task DocumentDefinesBackground(string rules, string markup)
    {
        const double X = 10;
        const double Y = 10;
        return ViewerWindow.Run($"<style>p {{ margin: 0 }} {rules}</style>{markup.Replace("{0}", Spaces)}", static window =>
        {
            Assert.NotEqual(Blue, window.FindPixel(X, Y));
            window.Viewer.SelectAll();
            Assert.Equal(Blue, window.FindPixel(X, Y));
            window.Viewer.ClearSelection();
            Assert.NotEqual(Blue, window.FindPixel(X, Y));
        });
    }

    // The lines at a text belong to its color.
    [Fact]
    public Task DocumentDefinesColorOfText()
    {
        const double X = 10;
        const double LineY = 11;
        const double UpperY = 2;
        return ViewerWindow.Run($"<style>{Colors}</style><div style='{LineStyle}'>{Spaces}</div>", static window =>
        {
            Assert.Equal(Avalonia.Media.Colors.Black, window.FindPixel(X, LineY));
            window.Viewer.SelectAll();
            Assert.Equal(Red, window.FindPixel(X, LineY));
            Assert.Equal(Blue, window.FindPixel(X, UpperY));
        });
    }

    // If the rule lacks a color for the text, the text stays visible on top of the new background.
    [Fact]
    public Task TextIsOnTopOfBackground()
    {
        const double X = 10;
        const double LineY = 11;
        return ViewerWindow.Run($"<style>::selection {{ background: #00f }}</style><div style='{LineStyle}'>{Spaces}</div>", static window =>
        {
            window.Viewer.SelectAll();
            Assert.Equal(Avalonia.Media.Colors.Black, window.FindPixel(X, LineY));
        });
    }

    [Theory]
    [InlineData("user-select: all", "second third")]
    [InlineData("-webkit-user-select: all", "second third")]
    [InlineData("user-select: auto", "")]
    public Task ClickSelectsWholeElement(string style, string expected)
    {
        const double X = 90;
        const double Y = 10;
        return ViewerWindow.Run($"<div>first word <b style='{style}'>second <i>third</i></b> fourth</div>", window =>
        {
            window.Click(X, Y);
            Assert.Equal(expected, window.Viewer.SelectedText);
        });
    }

    // The mouse starts in front of the element and ends in the middle of it.
    [Fact]
    public Task DragIncludesWholeElement()
    {
        const double StartX = 0;
        const double EndX = 90;
        const double Y = 10;
        return ViewerWindow.Run("<div>first word <b style='user-select: all'>second third</b> fourth</div>", static window =>
        {
            window.MoveMouse(StartX, Y);
            window.PressMouse(StartX, Y);
            window.MoveMouse(EndX, Y);
            window.ReleaseMouse(EndX, Y);
            Assert.Equal("first word second third", window.Viewer.SelectedText);
        });
    }
}
