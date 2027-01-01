using System.Threading.Tasks;
using Avalonia.Media;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// The state ":target" of the element that the last link in the message has led to
public sealed class LinkTargetTests
{
    private const int X = 10;
    private const int RowHeight = 40;

    private const string Rows = """
        <style>
            body { margin: 0 }
            a, p { display: block; height: 40px; margin: 0; background: red }
            p:target { background: blue }
            p:target + p { display: none }
        </style>
        <a href="#a"></a><a href="#b"></a><a href="#"></a><p id="a"></p><p id="b"></p>
        """;

    private static readonly Color Red = Color.FromRgb(0xFF, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, 0xFF);
    private static readonly Color White = Color.FromRgb(0xFF, 0xFF, 0xFF);

    [Fact]
    public Task LinkChangesStyleOfTarget()
    {
        return ViewerWindow.Run(Rows, static window =>
        {
            const int FirstTarget = 3 * RowHeight;
            const int SecondTarget = 4 * RowHeight;
            Assert.Equal(Red, window.FindPixel(X, FirstTarget + X));

            window.Click(X, X);
            Assert.Equal(Blue, window.FindPixel(X, FirstTarget + X));
            Assert.Equal(White, window.FindPixel(X, SecondTarget + X));

            window.Click(X, RowHeight + X);
            Assert.Equal(Red, window.FindPixel(X, FirstTarget + X));
            Assert.Equal(Blue, window.FindPixel(X, SecondTarget + X));

            // The start of the message is not an element.
            window.Click(X, (2 * RowHeight) + X);
            Assert.Equal(Red, window.FindPixel(X, SecondTarget + X));
        });
    }

    // A panel that is only visible as a target gets its place before the message scrolls to it.
    [Fact]
    public Task HiddenTargetAppears()
    {
        const string Markup = """
            <style>#a { display: none; height: 100px } #a:target { display: block }</style>
            <a href="#a" style="display: block; height: 900px">open</a><div id="a">text</div><p style="height: 900px"></p>
            """;
        return ViewerWindow.Run(Markup, static window =>
        {
            const int ExpectedPlace = 900;
            window.Click(X, X);
            Assert.Equal(ExpectedPlace, window.Scroller.Offset.Y);
        });
    }
}
