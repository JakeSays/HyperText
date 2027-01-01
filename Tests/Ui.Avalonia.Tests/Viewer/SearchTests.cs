using System.Threading.Tasks;
using Avalonia.Media;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Finding text in a message
public sealed class SearchTests
{
    [Fact]
    public Task MatchBecomesVisible()
    {
        return ViewerWindow.Run("<p style=\"margin: 0\">one</p><div style=\"height: 1000px\"></div><p style=\"margin: 0\">one</p>", static window =>
        {
            Assert.True(window.Viewer.Find("one"));
            Assert.Equal(0, window.Scroller.Offset.Y);
            window.Viewer.FindNext();
            Assert.InRange(window.Scroller.Offset.Y, 700, 1100);
            window.Viewer.FindNext();
            Assert.InRange(window.Scroller.Offset.Y, 0, 40);
        });
    }

    // The current match has another color.
    [Fact]
    public Task MatchesHaveColors()
    {
        return ViewerWindow.Run("<p style=\"margin: 0\">&nbsp;</p><p style=\"margin: 0\">&nbsp;</p>", static window =>
        {
            window.Viewer.Find(" ");
            Assert.Equal(2, window.Viewer.MatchCount);
            var current = window.FindPixel(1, 10);
            var other = window.FindPixel(1, 30);
            Assert.NotEqual(Colors.White, current);
            Assert.NotEqual(Colors.White, other);
            Assert.NotEqual(current, other);
            window.Viewer.FindNext();
            Assert.Equal(other, window.FindPixel(1, 10));
            Assert.Equal(current, window.FindPixel(1, 30));
            window.Viewer.ClearSearch();
            Assert.Equal(Colors.White, window.FindPixel(1, 10));
        });
    }

    // A match in a box that scrolls moves this box as well.
    [Fact]
    public Task MatchInBoxBecomesVisible()
    {
        return ViewerWindow.Run(
            "<div style=\"height: 60px; overflow: auto; background: white\"><div style=\"height: 400px\"></div><p style=\"margin: 0; background: red\">one</p></div>",
            static window =>
            {
                Assert.Equal(Colors.White, window.FindPixel(100, 50));
                window.Viewer.Find("one");
                var isVisible = false;
                for (var y = 0; y < 60; y += 5)
                {
                    isVisible |= window.FindPixel(100, y) == Colors.Red;
                }

                Assert.True(isVisible);
            });
    }

    [Fact]
    public Task NextMessageEndsSearch()
    {
        return ViewerWindow.Run("<p>one</p>", static async window =>
        {
            window.Viewer.Find("one");
            Assert.Equal(1, window.Viewer.MatchCount);
            await window.Viewer.Load("<p style=\"margin: 0\">one</p>");
            window.FindPixel(1, 1);
            Assert.Equal(0, window.Viewer.MatchCount);
            Assert.True(window.Viewer.Find("one"));
        });
    }
}
