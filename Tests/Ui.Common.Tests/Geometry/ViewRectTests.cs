using HyperText.Ui.Common.Geometry;
using Xunit;

namespace HyperText.Ui.Common.Tests.Geometry;

public sealed class ViewRectTests
{
    private static readonly ViewRect Area = new(10, 20, 30, 40);

    [Fact]
    public void AllEdgesBelongToArea()
    {
        Assert.True(Area.Contains(Area.TopLeft));
        Assert.True(Area.Contains(Area.BottomRight));
        Assert.True(Area.Contains(Area));
        Assert.False(Area.Contains(new ViewPoint(9.9, 20)));
        Assert.False(Area.Contains(Area.Inflate(1)));
    }

    [Fact]
    public void IntersectionIsCommonPart()
    {
        Assert.Equal(new ViewRect(15, 20, 25, 5), Area.Intersect(new ViewRect(15, 0, 100, 25)));
        Assert.Equal(default, Area.Intersect(new ViewRect(40, 20, 10, 10)));
    }

    [Fact]
    public void MarginChangesEachEdge()
    {
        Assert.Equal(new ViewRect(9, 18, 34, 46), Area.Inflate(1, 2, 3, 4));
        Assert.Equal(new ViewRect(60, 70, 0, 0), Area.Inflate(-50));
        Assert.Equal(new ViewRect(11, 22, 30, 40), Area.Translate(new ViewVector(1, 2)));
        Assert.Equal(new ViewPoint(25, 40), Area.Center);
    }
}
