using System.Collections.Immutable;
using System.Drawing;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Printing;
using Xunit;

namespace HyperText.Ui.Common.Tests.Printing;

// The second page is wider than the others, as with a page in landscape format.
public sealed class PreviewLayoutTests
{
    private static readonly ImmutableArray<SizeF> PageSizes = [new(100, 200), new(200, 100), new(100, 200)];

    [Fact]
    public void PagesAreInTheMiddle()
    {
        var layout = new PreviewLayout(PageSizes, 1, 10);
        Assert.Equal(new ViewSize(220, 540), layout.FindSize());
        Assert.Equal([new ViewRect(100, 10, 100, 200), new ViewRect(50, 220, 200, 100), new ViewRect(100, 330, 100, 200)], layout.FindPages(300));

        // A control that is too narrow scrolls, so the left edge has to stay visible.
        Assert.Equal(10, layout.FindPages(150)[1].Left);
    }

    [Fact]
    public void ZoomDoesNotChangeSpacing()
    {
        var layout = new PreviewLayout(PageSizes, 0.5, 10);
        Assert.Equal(new ViewSize(120, 290), layout.FindSize());
        Assert.Equal(new ViewRect(10, 120, 100, 50), layout.FindPages(120)[1]);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(219, 0)]
    [InlineData(220, 1)]
    [InlineData(329, 1)]
    [InlineData(330, 2)]
    [InlineData(9999, 2)]
    public void HeightBelongsToPage(double height, int expectedPage)
    {
        Assert.Equal(expectedPage, new PreviewLayout(PageSizes, 1, 10).FindPage(height));
    }

    [Theory]
    [InlineData(420, 120, false, 2)]
    [InlineData(420, 120, true, 0.5)]
    [InlineData(1, 1, true, 0.05)]
    public void LargestPageFits(double width, double height, bool wholePage, double expectedZoom)
    {
        Assert.Equal(expectedZoom, PreviewLayout.FindFittingZoom(PageSizes, new ViewSize(width, height), 10, wholePage));
    }
}
