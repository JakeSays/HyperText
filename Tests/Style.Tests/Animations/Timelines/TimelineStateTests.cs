using HyperText.Css;
using HyperText.Style.Animations.Timelines;
using HyperText.Style.Values;
using Xunit;

namespace HyperText.Style.Tests.Animations.Timelines;

// The parts of a timeline, such as "entry"
public sealed class TimelineStateTests
{
    // An element with 100 pixels in a window with 300 pixels. It comes into view after 200 pixels.
    private static readonly TimelineState SmallElement = new(200, 1000, 200, 600, 100, 100);

    // An element with 500 pixels in the same window
    private static readonly TimelineState LargeElement = new(200, 1000, 200, 1000, 500, 500);

    [Theory]
    [InlineData("cover", 200, 600)]
    [InlineData("contain", 300, 500)]
    [InlineData("entry", 200, 300)]
    [InlineData("entry-crossing", 200, 300)]
    [InlineData("exit", 500, 600)]
    [InlineData("exit-crossing", 500, 600)]
    [InlineData("scroll", 0, 1000)]
    public void PartsOfSmallElement(string name, double start, double end)
    {
        CheckRange(SmallElement, name, start, end);
    }

    // The window is inside of the element while the two edges of the element are outside.
    [Theory]
    [InlineData("cover", 200, 1000)]
    [InlineData("contain", 500, 700)]
    [InlineData("entry", 200, 500)]
    [InlineData("entry-crossing", 200, 700)]
    [InlineData("exit", 700, 1000)]
    [InlineData("exit-crossing", 500, 1000)]
    public void PartsOfLargeElement(string name, double start, double end)
    {
        CheckRange(LargeElement, name, start, end);
    }

    [Fact]
    public void ScrollContainerDoesNotHaveParts()
    {
        var state = new TimelineState(0, 400, 0, 400);

        Assert.Equal(0.25, state.FindProgress(new TimelineBoundary(CssValueKeyword.Entry, StyleLength.CreatePercentage(25))));
        Assert.Equal(0.25, state.FindProgress(new TimelineBoundary(null, StyleLength.CreatePixels(100))));
    }

    [Fact]
    public void ContentWithoutOverflowDoesNotMove()
    {
        Assert.False(new TimelineState(0, 0, 0, 0).IsActive);
        Assert.False(TimelineState.Missing.IsActive);
        Assert.True(SmallElement.IsActive);
        Assert.Equal(0, SmallElement.Progress);
    }

    private static void CheckRange(TimelineState state, string name, double start, double end)
    {
        var keyword = CssValueKeywords.Find(name)!.Value;
        var first = state.FindProgress(new TimelineBoundary(keyword, StyleLength.CreatePercentage(0)));
        var last = state.FindProgress(new TimelineBoundary(keyword, StyleLength.CreatePercentage(100)));
        Assert.Equal(start, state.FindPosition(first), 3);
        Assert.Equal(end, state.FindPosition(last), 3);
    }
}
