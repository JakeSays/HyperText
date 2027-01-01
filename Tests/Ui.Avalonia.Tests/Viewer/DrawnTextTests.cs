using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Media;
using HyperText.Ui.Avalonia.Transfer;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Selecting and finding the text of SVG images
public sealed class DrawnTextTests
{
    // Each letter is wide enough for the mouse, and the texts are far away from each other.
    private const string Drawing = """
        <div>before <svg width=300 height=150 style="display: block">
            <rect width=300 height=150 fill="#fff" />
            <text x=20 y=40 font-size=30>One <tspan fill=red>two</tspan></text>
            <g transform="translate(0 60)"><text x=20 y=40 font-size=30>three</text></g>
        </svg></div>after
        """;

    [Fact]
    public Task WholeMessageContainsEachTextOnItsOwnLine()
    {
        return ViewerWindow.Run(Drawing, static window =>
        {
            window.Viewer.SelectAll();
            Assert.Equal("before\nOne two\nthree\nafter", window.Viewer.SelectedText.ReplaceLineEndings("\n"));
        });
    }

    [Fact]
    public Task MouseSelectsLetters()
    {
        const double FirstY = 50;
        const double SecondY = 110;
        return ViewerWindow.Run(Drawing, static window =>
        {
            window.PressMouse(0, FirstY);
            window.MoveMouse(250, FirstY);
            window.ReleaseMouse(250, FirstY);
            Assert.Equal("One two", window.Viewer.SelectedText);

            // Otherwise, the user would drag the selected text somewhere else.
            window.Viewer.ClearSelection();
            window.PressMouse(0, FirstY);
            window.MoveMouse(100, SecondY);
            window.ReleaseMouse(100, SecondY);
            Assert.Equal("One two\nthree", window.Viewer.SelectedText.ReplaceLineEndings("\n"));
        });
    }

    [Fact]
    public Task DoubleClickSelectsWord()
    {
        return ViewerWindow.Run(Drawing, static window =>
        {
            window.Click(90, 50, 2);
            Assert.Equal("two", window.Viewer.SelectedText.Trim());
            window.Click(40, 110, 2);
            Assert.Equal("three", window.Viewer.SelectedText);
        });
    }

    // Only the texts are marked, and not the shapes around them.
    [Theory]
    [InlineData("", false)]
    [InlineData("::selection { background: #00f }", true)]
    public Task TextIsMarked(string rules, bool isBlue)
    {
        const double TextX = 21;
        const double TextY = 33;
        return ViewerWindow.Run($"<style>{rules}</style>{Drawing}", window =>
        {
            Assert.Equal(Colors.White, window.FindPixel(TextX, TextY));
            window.Viewer.SelectAll();
            var color = window.FindPixel(TextX, TextY);
            Assert.NotEqual(Colors.White, color);
            Assert.Equal(isBlue, color == Color.FromRgb(0, 0, byte.MaxValue));
            Assert.Equal(Colors.White, window.FindPixel(200, 150));
        });
    }

    // An image that does not contain any text is marked as a whole, like any other picture.
    [Fact]
    public Task DrawingWithoutTextIsMarked()
    {
        return ViewerWindow.Run("a <svg width=100 height=100><rect width=100 height=100 fill='#fff' /></svg> b", static window =>
        {
            window.Viewer.SelectAll();
            Assert.NotEqual(Colors.White, window.FindPixel(60, 50));
        });
    }

    [Fact]
    public Task SearchFindsText()
    {
        return ViewerWindow.Run(Drawing + "<p>one two", static window =>
        {
            AssertMatches(window, "one two", 2);
            AssertMatches(window, "THREE", 1);
            AssertMatches(window, "two three", 0);
        });
    }

    // The words of a copy are in the document only once.
    [Fact]
    public Task CopyWithUseDoesNotCount()
    {
        const string Markup = "<svg width=300 height=150><text id=a x=20 y=40>word</text><use href='#a' y=50 /></svg>";
        return ViewerWindow.Run(Markup, static window =>
        {
            window.Viewer.SelectAll();
            Assert.Equal("word", window.Viewer.SelectedText);
            AssertMatches(window, "word", 1);
        });
    }

    [Fact]
    public Task HtmlInDrawingCanBeSelected()
    {
        const string Markup = """
            before<svg width=300 height=150 style="display: block" viewBox="0 0 150 75">
                <foreignObject x=10 y=10 width=130 height=60><p style="margin: 0">first</p><p style="margin: 0">second</p></foreignObject>
            </svg>after
            """;
        return ViewerWindow.Run(Markup, static window =>
        {
            window.Viewer.SelectAll();
            Assert.Equal("before\nfirst\nsecond\nafter", window.Viewer.SelectedText.ReplaceLineEndings("\n").Replace("\n\n", "\n"));
            AssertMatches(window, "second", 1);

            // The view box doubles the size of the lines.
            window.Click(30, 100, 2);
            Assert.Equal("second", window.Viewer.SelectedText);
        });
    }

    // The parts of a drawing refer to each other, and they need the rules of the style sheets.
    [Fact]
    public Task CopyContainsWholeDrawing()
    {
        const string Markup = """
            <style>.c { stroke: red }</style>
            a <svg id=s width=300 height=150><defs><linearGradient id=g><stop offset=1 /></linearGradient></defs>
            <rect class=c width=10 height=10 fill="url(#g)" onclick="go()" /><use href="#g" /><text x=20 y=40>word</text></svg> b
            """;
        return ViewerWindow.Run(Markup, static async window =>
        {
            window.Viewer.SelectAll();
            var copy = await FindCopy(window);
            Assert.Contains("<linearGradient id=\"g\"", copy, StringComparison.Ordinal);
            Assert.Contains("fill=\"url(#g)\"", copy, StringComparison.Ordinal);
            Assert.Contains("href=\"#g\"", copy, StringComparison.Ordinal);
            Assert.Contains("stroke: red", copy, StringComparison.Ordinal);
            Assert.Contains(">word</text>", copy, StringComparison.Ordinal);
            Assert.DoesNotContain("onclick", copy, StringComparison.Ordinal);
        });
    }

    [Fact]
    public Task CopyContainsSelectedWordsOfDrawing()
    {
        return ViewerWindow.Run(Drawing, static async window =>
        {
            window.PressMouse(30, 50);
            window.MoveMouse(100, 110);
            window.ReleaseMouse(100, 110);
            var copy = await FindCopy(window);
            Assert.DoesNotContain("<svg", copy, StringComparison.Ordinal);
            Assert.DoesNotContain("<rect", copy, StringComparison.Ordinal);
            Assert.Contains("two</div>", copy, StringComparison.Ordinal);
            Assert.Contains("<div>three</div>", copy, StringComparison.Ordinal);
        });
    }

    private static async Task<string> FindCopy(ViewerWindow window)
    {
        await window.Viewer.Copy();
        var clipboard = TopLevel.GetTopLevel(window.Viewer)!.Clipboard!;
        return ClipboardMarkup.Decode((await clipboard.TryGetValueAsync(ClipboardMarkup.Format))!);
    }

    private static void AssertMatches(ViewerWindow window, string text, int count)
    {
        window.Viewer.Find(text);
        Assert.Equal(count, window.Viewer.MatchCount);
    }
}
