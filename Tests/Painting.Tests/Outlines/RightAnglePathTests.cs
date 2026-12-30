using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using HyperText.Painting.Geometry;
using HyperText.Painting.Outlines;
using Xunit;

namespace HyperText.Painting.Tests.Outlines;

public sealed class RightAnglePathTests
{
    [Fact]
    public void SingleRectangleStaysOne()
    {
        var path = RightAnglePath.Create([new PaintRect(10, 10, 30, 20)], 2, 3);
        Assert.Equal(new PaintRect(5, 5, 35, 25), path.Rectangle);
    }

    // The outline of a small box cannot go beyond its middle.
    [Fact]
    public void NegativeDistanceHasLimit()
    {
        var path = RightAnglePath.Create([new PaintRect(10, 10, 30, 20)], -8, 1);
        Assert.Equal(new PaintRect(17, 14, 23, 16), path.Rectangle);
    }

    // Two lines of a text that touch each other
    [Fact]
    public void TouchingRectanglesHaveOneOutline()
    {
        var path = RightAnglePath.Create([new PaintRect(20, 0, 60, 10), new PaintRect(0, 10, 40, 20)], 0, 0);
        var corners = Assert.Single(path.Contours).Corners;
        List<Vector2> expected = [new(20, 0), new(60, 0), new(60, 10), new(40, 10), new(40, 20), new(0, 20), new(0, 10), new(20, 10)];
        Assert.Equal(expected.Order(new CornerComparer()), corners.Order(new CornerComparer()));
        Assert.Null(path.Rectangle);
    }

    [Fact]
    public void SeparateRectanglesHaveTwoOutlines()
    {
        var path = RightAnglePath.Create([new PaintRect(0, 0, 10, 10), new PaintRect(20, 0, 30, 10)], 0, 0);
        Assert.Equal(2, path.Contours.Length);
        Assert.Equal(new PaintRect(0, 0, 30, 10), path.FindBounds());
    }

    // The inner corners of the shape move in the other direction than the outer ones.
    [Fact]
    public void ShapeShrinksOnAllSides()
    {
        var path = RightAnglePath.Create([new PaintRect(0, 0, 40, 10), new PaintRect(0, 10, 20, 30)], 0, 0).Shrink(2);
        var corners = Assert.Single(path.Contours).Corners;
        List<Vector2> expected = [new(2, 2), new(38, 2), new(38, 8), new(18, 8), new(18, 28), new(2, 28)];
        Assert.Equal(expected.Order(new CornerComparer()), corners.Order(new CornerComparer()));
    }

    // A frame has a second line inside, and it shrinks away from the hole.
    [Fact]
    public void HoleGrows()
    {
        List<PaintRect> frame = [new(0, 0, 40, 10), new(0, 30, 40, 40), new(0, 0, 10, 40), new(30, 0, 40, 40)];
        var path = RightAnglePath.Create(frame, 0, 0).Shrink(2);
        Assert.Equal(2, path.Contours.Length);
        var hole = path.Contours.Single(contour => contour.Corners.Contains(new Vector2(8, 8)));
        Assert.Contains(new Vector2(32, 32), hole.Corners);
    }

    [Fact]
    public void NothingIsAroundEmptyRectangles()
    {
        Assert.True(RightAnglePath.Create([new PaintRect(5, 5, 5, 20)], 0, 0).IsEmpty);
    }

    // The two corners at the end of a short line become smaller, so that both fit.
    [Fact]
    public void CornersFitIntoShortLines()
    {
        var path = RightAnglePath.Create([new PaintRect(0, 0, 100, 10)], 0, 0).Round(new CornerRadii(20), new CornerRadii(20));
        Assert.Contains(new Vector2(100, 5), path.Points);
        Assert.Contains(new Vector2(80, 0), path.Points);
        Assert.Equal(new PaintRect(0, 0, 100, 10), path.FindBounds());
    }

    private sealed class CornerComparer : IComparer<Vector2>
    {
        public int Compare(Vector2 first, Vector2 second)
        {
            return (first.X, first.Y).CompareTo((second.X, second.Y));
        }
    }
}
