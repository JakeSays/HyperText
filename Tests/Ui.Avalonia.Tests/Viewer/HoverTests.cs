using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// The states ":hover" and ":active" of style sheets
public sealed class HoverTests
{
    private const int X = 10;
    private const int RowHeight = 40;

    private static readonly Color Red = Color.FromRgb(0xFF, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, 0xFF);

    [Fact]
    public Task ElementUnderMouseChanges()
    {
        const string Markup = "<style>p { height: 40px; margin: 0; background: red; } p:hover { background: blue; }</style><p><p>";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.MoveMouse(X, X);
            Assert.Equal(Blue, window.FindPixel(X, X));
            Assert.Equal(Red, window.FindPixel(X, X + RowHeight));

            window.MoveMouse(X, X + RowHeight);
            Assert.Equal(Red, window.FindPixel(X, X));
            Assert.Equal(Blue, window.FindPixel(X, X + RowHeight));
        });
    }

    // The mouse does not move, but something else is under it.
    [Fact]
    public Task ScrollingChangesHoveredElement()
    {
        const string Markup =
            "<style>p { height: 400px; margin: 0; background: red; } p:hover { background: blue; }</style><p><p><p>";
        return ViewerWindow.Run(Markup, static window =>
        {
            const int ParagraphHeight = 400;
            window.MoveMouse(X, X);
            window.Scroller.Offset = new Vector(0, ParagraphHeight);

            Assert.Equal(Blue, window.FindPixel(X, ParagraphHeight + X));
        });
    }

    [Theory]
    [InlineData("div:active { background: blue; }")]
    [InlineData("a:active { background: blue; }")]
    public Task PressedElementChanges(string rule)
    {
        var markup = $"<style>div {{ height: 40px; }} a {{ display: block; height: 100%; }} div {{ background: red; }} {rule}</style><div><a href='#x'></a></div>";
        return ViewerWindow.Run(markup, static window =>
        {
            window.PressMouse(X, X);
            Assert.Equal(Blue, window.FindPixel(X, X));
            window.ReleaseMouse(X, X);
            Assert.Equal(Red, window.FindPixel(X, X));
        });
    }
}
