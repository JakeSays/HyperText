using System;
using System.Linq;
using HyperText.Dom.Svg;
using Xunit;

namespace HyperText.Dom.Tests;

// Paths and distances along them. Many cases come from the Web Platform Tests, svg/path/interfaces.
public sealed class SvgPathTests
{
    private const double Tolerance = 0.0005;

    [Theory]
    [InlineData("M 0 0 H 100 V 100 H 0 Z", "M 0 0 L 100 0 L 100 100 L 0 100 Z")]
    [InlineData("M 0 0 C 30,90 25,10 50,10 S 70,90 90,90", "M 0 0 C 30 90 25 10 50 10 C 75 10 70 90 90 90")]
    [InlineData("M 0 0 S 10 10 20 0", "M 0 0 C 0 0 10 10 20 0")]
    [InlineData("M 0 0 Q 30 30 30 60 t 30 0 30 0", "M 0 0 C 20 20 30 40 30 60 C 30 80 40 80 60 60 C 80 40 90 40 90 60")]
    [InlineData("m 10 20 l 30 0", "M 10 20 L 40 20")]
    [InlineData("m 10 20 h 5 v 5 z m 1 1 l 1 1", "M 10 20 L 15 20 L 15 25 Z M 11 21 L 12 22")]
    [InlineData("M 6 10 A 10 10 10 0 0 15 10", "M 6 10 C 8.8305 11.4263 12.1695 11.4263 15 10")]
    [InlineData("M 0 0 A 0 10 0 0 0 5 5", "M 0 0 L 5 5")]
    [InlineData("M 5 5 A 10 10 0 0 0 5 5", "M 5 5")]
    [InlineData("", "")]
    public void ThreeCommandsAreEnough(string text, string expected)
    {
        var actual = CreatePath(text).GetNormalizedPathData();
        var expectedSegments = SvgPathSegment.ParseList(expected);
        Assert.Equal(expectedSegments.Select(segment => segment.Command), actual.Select(segment => segment.Command));
        foreach (var (expectedSegment, segment) in expectedSegments.Zip(actual))
        {
            Assert.All(expectedSegment.Values.Zip(segment.Values), pair => Assert.Equal(pair.First, pair.Second, Tolerance));
        }
    }

    [Fact]
    public void ALargeArcBecomesSeveralCurves()
    {
        var segments = CreatePath("M 0 0 A 10 10 0 1 0 20 0").GetNormalizedPathData();
        Assert.True(segments.Length > 2);
        Assert.All(segments.Skip(1), segment => Assert.Equal('C', segment.Command));
        Assert.Equal([20, 0], segments[^1].Values.Skip(4));
    }

    [Fact]
    public void ThePathDataReplacesTheAttribute()
    {
        var path = CreatePath("M 99 99");
        path.PathData = [new('m', [5, 5]), new('l', [3, 4]), new('z', [])];
        Assert.Equal("m 5 5 l 3 4 Z", path.GetAttribute("d"));

        // This is not a path, because the start is missing.
        path.PathData = [new('L', [10, 10])];
        Assert.False(path.HasAttribute("d"));
        path.SetAttribute("d", "M 1 1");
        path.PathData = [];
        Assert.False(path.HasAttribute("d"));
        path.PathData = default;
        Assert.Empty(path.PathData);
    }

    [Theory]
    [InlineData("M 0 0 L 100 0 L 100 100", 200)]
    [InlineData("M 0 0 L 100 0 Z M 200 0 L 300 0", 300)]
    [InlineData("M 0 0 A 50 50 0 0 1 100 0", 157.0796)]
    [InlineData("M 0 0 A 50 -50 0 0 1 100 0", 157.0796)]
    [InlineData("M 0 0 A 1 1 0 0 1 100 0", 157.0796)]
    [InlineData("M 30 40", 0)]
    [InlineData("", 0)]
    public void APathHasALength(string text, double expected)
    {
        // The curves differ from a circle by less than 0.03 percent.
        Assert.Equal(expected, CreatePath(text).GetTotalLength(), 0.05);
    }

    [Theory]
    [InlineData("M 0 0 L 100 0 L 100 100", 0, "0 0")]
    [InlineData("M 0 0 L 100 0 L 100 100", 50, "50 0")]
    [InlineData("M 0 0 L 100 0 L 100 100", 150, "100 50")]
    [InlineData("M 0 0 L 100 0 L 100 100", 1000, "100 100")]
    [InlineData("M 0 0 L 100 0 L 100 100", -1, "0 0")]
    [InlineData("M 0 0 A 50 50 0 0 1 100 0", 78.5398, "50 -50")]
    [InlineData("M 0 0 A 50 50 0 0 0 100 0", 78.5398, "50 50")]
    [InlineData("M 30 40", 5, "30 40")]
    [InlineData("M 1 2 M 10 20 h 5", 0, "1 2")]
    [InlineData("M 1 2 M 10 20 h 5", 1, "11 20")]
    public void ADistanceLeadsToAPoint(string text, double distance, string expected)
    {
        var expectedPoint = SvgPathSegment.ParseList($"M {expected}")[0].Values;
        var point = CreatePath(text).GetPointAtLength(distance);
        Assert.Equal(expectedPoint[0], point.X, 0.05);
        Assert.Equal(expectedPoint[1], point.Y, 0.05);
    }

    [Theory]
    [InlineData("M 0 0 L 100 0 L 100 100", -10, "M 0 0")]
    [InlineData("M 0 0 L 100 0 L 100 100", 0, "M 0 0")]
    [InlineData("M 0 0 L 100 0 L 100 100", 50, "L 100 0")]
    [InlineData("M 0 0 L 100 0 L 100 100", 100, "L 100 0")]
    [InlineData("M 0 0 L 100 0 L 100 100", 150, "L 100 100")]
    [InlineData("M 0 0 L 100 0 L 100 100", 1000, "L 100 100")]
    [InlineData("M 30 40", 0, "M 30 40")]
    [InlineData("M 0 0 h 100", 50, "h 100")]
    [InlineData("M 0 0 A 50 50 0 0 1 100 0", 10, "A 50 50 0 0 1 100 0")]
    [InlineData("M 0 0 C 0 50 100 50 100 0", 10, "C 0 50 100 50 100 0")]
    [InlineData("M 0 0 Q 50 50 100 0 L 300 0", 10, "Q 50 50 100 0")]
    [InlineData("M 0 0 Q 50 50 100 0 L 300 0", 250, "L 300 0")]
    [InlineData("M 0 0 Q 1 1 2 0 T 200 0", 100, "T 200 0")]
    [InlineData("M 0 0 L 100 0 Z M 200 0 L 300 0", 150, "Z")]
    [InlineData("M 0 0 L 100 0 Z M 200 0 L 300 0", 250, "L 300 0")]
    [InlineData("", 10, null)]
    public void ADistanceLeadsToACommand(string text, double distance, string? expected)
    {
        Assert.Equal(expected, CreatePath(text).GetPathSegmentAtLength(distance)?.ToString());
    }

    [Fact]
    public void SomeDistancesAreNotPossible()
    {
        var path = CreatePath("M 0 0 L 100 0");
        Assert.Throws<ArgumentOutOfRangeException>(() => path.GetPointAtLength(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => path.GetPathSegmentAtLength(double.NegativeInfinity));
        Assert.Equal(DomErrorKind.InvalidState, Assert.Throws<DomException>(() => CreatePath("").GetPointAtLength(0)).Kind);
    }

    [Fact]
    public void TheLengthFollowsTheAttribute()
    {
        var path = CreatePath("M 0 0 L 100 0");
        Assert.Equal(100, path.GetTotalLength());
        path.SetAttribute("d", "M 0 0 L 50 0");
        Assert.Equal(50, path.GetTotalLength());
        path.RemoveAttribute("d");
        Assert.Equal(0, path.GetTotalLength());
    }

    private static SvgPathElement CreatePath(string text)
    {
        var path = new Page("<svg><path id=x></path></svg>").FindElement<SvgPathElement>();
        path.SetAttribute("d", text);
        return path;
    }
}
