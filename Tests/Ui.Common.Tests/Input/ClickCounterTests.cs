using System;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;
using Xunit;

namespace HyperText.Ui.Common.Tests.Input;

public sealed class ClickCounterTests
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(500);

    [Fact]
    public void ClicksAtSamePlaceBelongTogether()
    {
        var counter = new ClickCounter(Pause, 4);
        Assert.Equal(1, Click(counter, 10, 0));
        Assert.Equal(2, Click(counter, 13, 400));
        Assert.Equal(3, Click(counter, 9, 900));
    }

    // The time and the distance start at the last click, not at the first one.
    [Theory]
    [InlineData(10, 501, 1)]
    [InlineData(10, 500, 2)]
    [InlineData(15, 100, 1)]
    [InlineData(14, 100, 2)]
    [InlineData(5, 100, 1)]
    public void DistanceAndPauseAreLimited(double x, int milliseconds, int expectedCount)
    {
        var counter = new ClickCounter(Pause, 4);
        Click(counter, 10, 0);
        Assert.Equal(expectedCount, Click(counter, x, milliseconds));
    }

    [Fact]
    public void OtherButtonStartsAgain()
    {
        var counter = new ClickCounter(Pause, 4);
        Click(counter, 10, 0);
        Assert.Equal(1, counter.Count(new ViewPoint(10, 10), PointerButtons.Right, default));
        Assert.Equal(1, Click(counter, 10, 0));
        Assert.Equal(2, Click(counter, 10, 0));
    }

    private static int Click(ClickCounter counter, double x, int milliseconds)
    {
        return counter.Count(new ViewPoint(x, 10), PointerButtons.Left, TimeSpan.FromMilliseconds(milliseconds));
    }
}
