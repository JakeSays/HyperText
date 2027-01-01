using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// The look of the caret. It is at the start of the only line, which consists of spaces with a width
// of about 12 pixels.
public sealed class CaretTests
{
    private const int LastPixel = 60;
    private const int MiddleY = 20;

    private static readonly Color Red = Color.FromRgb(byte.MaxValue, 0, 0);

    [Theory]
    [InlineData("caret-color: #f00", 1, 3)]
    [InlineData("caret-color: #f00; caret-shape: bar", 1, 3)]
    [InlineData("caret-color: #f00; caret-shape: block", 11, 13)]
    [InlineData("caret-color: #f00; caret-shape: underscore", 0, 0)]
    [InlineData("color: #f00", 1, 3)]
    [InlineData("color: #f00; caret-color: #00f", 0, 0)]
    public Task StyleDefinesColorAndShape(string style, int minimum, int maximum)
    {
        return EditorWindow.Run(CreateLine(style), window => Assert.InRange(CountRedPixels(window, MiddleY), minimum, maximum));
    }

    [Fact]
    public Task UnderscoreIsBelowLetter()
    {
        const int LineHeight = 40;
        return EditorWindow.Run(CreateLine("caret-color: #f00; caret-shape: underscore"), static window =>
        {
            var width = Enumerable.Range(MiddleY, LineHeight).Max(y => CountRedPixels(window, y));
            Assert.InRange(width, 11, 13);
        });
    }

    // If the color is missing, the letter behind the block has to stay visible.
    [Fact]
    public Task BlockIsTransparent()
    {
        return EditorWindow.Run(CreateLine("caret-shape: block; color: #000"), static window =>
        {
            var colors = Enumerable.Range(0, LastPixel).Select(x => window.FindPixel(x, MiddleY)).Distinct();
            Assert.Contains(colors, static color => color.R is > 100 and < 150 && color.R == color.G && color.G == color.B);
        });
    }

    [Fact]
    public Task CaretCanStayVisible()
    {
        return EditorWindow.Run(CreateLine("caret-color: #f00; caret-animation: manual"), static async window =>
        {
            for (var i = 0; i < 4; i++)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken);
                window.Update();
                Assert.NotEqual(0, CountRedPixels(window, MiddleY));
            }
        });
    }

    // A message can cut off a long line, but the user has to see the whole line while the caret is
    // in it. Here, the last letter only fits partly.
    [Fact]
    public Task LineWithCaretIsComplete()
    {
        const string Style = "font: 20px/20px \"Courier New\", monospace; width: 100px; overflow: hidden; white-space: nowrap; text-overflow: \"\"; color: #f00";
        const string Line = "\u2588\u2588\u2588\u2588\u2588\u2588\u2588\u2588\u2588\u2588\u2588\u2588";
        return EditorWindow.Run($"<div>x</div><div id=x style='{Style}'>{Line}</div><div>x</div>", static window =>
        {
            window.Click(5, 10);
            var width = CountRow(window);
            Assert.InRange(width, 70, 98);
            window.Press(Key.Down);
            Assert.InRange(CountRow(window), width + 2, 100);
            window.Press(Key.Down);
            Assert.Equal(width, CountRow(window));
        });

        static int CountRow(EditorWindow window)
        {
            const int RowLength = 150;
            const int RowCount = 60;
            window.Update();
            return Enumerable.Range(0, RowCount).Max(y => Enumerable.Range(0, RowLength).Count(x => window.FindPixel(x, y) == Red));
        }
    }

    private static string CreateLine(string style)
    {
        return $"<div style='font: 20px/20px \"Courier New\", monospace; {style}'>&nbsp;&nbsp;</div>";
    }

    private static int CountRedPixels(EditorWindow window, int y)
    {
        return Enumerable.Range(0, LastPixel).Count(x => window.FindPixel(x, y) == Red);
    }
}
