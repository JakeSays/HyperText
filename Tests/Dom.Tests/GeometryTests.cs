using System;
using System.Linq;
using HyperText.Dom.Geometry;
using Xunit;

namespace HyperText.Dom.Tests;

// Points, rectangles and matrices. Many of the values come from the Web Platform Tests,
// css/geometry.
public sealed class GeometryTests
{
    private const int Precision = 9;

    [Fact]
    public void APointHasAPerspective()
    {
        Assert.Equal(1, default(DomPoint).W);
        Assert.Equal(new DomPoint(0, 0), default);
        Assert.Equal(new DomPoint(0, 0).GetHashCode(), default(DomPoint).GetHashCode());
        Assert.NotEqual(new DomPoint(1, 2), new DomPoint(1, 2, 0, 0));
        Assert.True(new DomPoint(1, 2) != new DomPoint(1, 3));
    }

    [Theory]
    [InlineData(1, "15 2")]
    [InlineData(2, "20 2")]
    [InlineData(0, "10 2")]
    public void ThePerspectiveScalesAMovement(double w, string expected)
    {
        var point = new DomPoint(10, 2, 0, w);
        Assert.Equal(expected, point.Transform(DomMatrix.Identity.Translate(5, 0)).ToString());
    }

    [Fact]
    public void ARectangleCanHaveANegativeSize()
    {
        var rectangle = new DomRectangle(10, 20, -4, -6);
        Assert.Equal(6, rectangle.Left);
        Assert.Equal(14, rectangle.Top);
        Assert.Equal(10, rectangle.Right);
        Assert.Equal(20, rectangle.Bottom);
        Assert.True(double.IsNaN(new DomRectangle(double.NaN, 0, 1, 1).Left));
    }

    [Fact]
    public void AShapeKnowsItsBounds()
    {
        var quad = new DomQuad(new(10, 0), new(0, 5), new(-3, 2), new(4, 9));
        Assert.Equal(new DomRectangle(-3, 0, 13, 9), quad.GetBounds());
        Assert.Equal("1 2, 4 2, 4 6, 1 6", new DomQuad(new DomRectangle(1, 2, 3, 4)).ToString());
        Assert.True(double.IsNaN(new DomQuad(new(double.NaN, 0), new(1, 1), new(2, 2), new(3, 3)).GetBounds().X));
    }

    [Fact]
    public void AMatrixHasSixOrSixteenValues()
    {
        var plane = new DomMatrix([1, 2, 3, 4, 5, 6]);
        Assert.True(plane.Is2D);
        Assert.Equal("matrix(1, 2, 3, 4, 5, 6)", plane.ToString());
        Assert.Equal([1, 2, 0, 0, 3, 4, 0, 0, 0, 0, 1, 0, 5, 6, 0, 1], plane.ToImmutableArray());

        var space = new DomMatrix(plane.ToImmutableArray().AsSpan());
        Assert.False(space.Is2D);
        Assert.Equal("matrix3d(1, 2, 0, 0, 3, 4, 0, 0, 0, 0, 1, 0, 5, 6, 0, 1)", space.ToString());
        Assert.False(plane == space);
        Assert.Throws<ArgumentException>(() => new DomMatrix([1, 2, 3]));
    }

    [Fact]
    public void AMatrixNeverChanges()
    {
        var matrix = new DomMatrix(1, 2, 3, 4, 5, 6);
        matrix.Translate(1, 2, 3);
        matrix.Rotate(10);
        matrix.Invert();
        Assert.Equal(new DomMatrix(1, 2, 3, 4, 5, 6), matrix);
        Assert.True(DomMatrix.Identity.IsIdentity);
        Assert.False(matrix.IsIdentity);
    }

    // The last operation happens first.
    [Fact]
    public void OperationsHaveTheOrderOfStyleSheets()
    {
        var matrix = DomMatrix.Identity.Translate(10, 20).Scale(2);
        Assert.Equal("12 24", matrix.TransformPoint(new DomPoint(1, 2)).ToString());
        Assert.Equal("matrix(2, 0, 0, 2, 10, 20)", matrix.ToString());
        Assert.Equal("matrix(31, 46, 39, 58, 52, 76)", new DomMatrix(1, 2, 3, 4, 5, 6).Multiply(new DomMatrix(7, 8, 9, 10, 11, 12)).ToString());
    }

    [Theory]
    [InlineData(0, "matrix(1, 0, 0, 1, 0, 0)")]
    [InlineData(90, "matrix(0, 1, -1, 0, 0, 0)")]
    [InlineData(180, "matrix(-1, 0, 0, -1, 0, 0)")]
    [InlineData(-90, "matrix(0, -1, 1, 0, 0, 0)")]
    [InlineData(450, "matrix(0, 1, -1, 0, 0, 0)")]
    [InlineData(-630, "matrix(0, 1, -1, 0, 0, 0)")]
    public void QuarterTurnsAreExact(double angle, string expected)
    {
        Assert.Equal(expected, DomMatrix.Identity.Rotate(angle).ToString());
    }

    [Fact]
    public void ARotationCanHaveAnyAxis()
    {
        AssertEqual(DomMatrix.Identity.Rotate(30), DomMatrix.Identity.RotateAroundAxis(0, 0, 5, 30));
        AssertEqual(DomMatrix.Identity.Rotate(45), DomMatrix.Identity.RotateToward(3, 3));
        Assert.True(DomMatrix.Identity.RotateToward(0, 0).IsIdentity);
        Assert.Same(DomMatrix.Identity, DomMatrix.Identity.RotateAroundAxis(0, 0, 0, 30));
        Assert.True(DomMatrix.Identity.Rotate(0, 0, 30).Is2D);

        var expected = DomMatrix.Identity
            .RotateAroundAxis(0, 0, 1, 30)
            .RotateAroundAxis(0, 1, 0, 20)
            .RotateAroundAxis(1, 0, 0, 10);
        AssertEqual(expected, DomMatrix.Identity.Rotate(10, 20, 30));
        Assert.False(expected.Is2D);
    }

    [Fact]
    public void AChangeOfTheSizeCanHaveAnOrigin()
    {
        Assert.Equal("matrix(2, 0, 0, 3, -4, -10)", DomMatrix.Identity.Scale(2, 3, 1, new(4, 5)).ToString());
        Assert.Equal("matrix(2, 0, 0, 2, 0, 0)", DomMatrix.Identity.Scale(2).ToString());
        Assert.False(DomMatrix.Identity.ScaleUniformly(2).Is2D);
        Assert.Equal(-3, DomMatrix.Identity.ScaleUniformly(2, new(1, 2, 3)).M43);
    }

    [Fact]
    public void ASkewUsesTheTangent()
    {
        Assert.Equal("matrix(1, 0, 1, 1, 0, 0)", DomMatrix.Identity.SkewX(45).ToString());
        Assert.Equal("matrix(1, -1, 0, 1, 0, 0)", DomMatrix.Identity.SkewY(-45).ToString());
        Assert.Equal(Math.Tan(Math.PI / 6), DomMatrix.Identity.SkewX(30).M21, Precision);
    }

    [Fact]
    public void AFlipExchangesTwoSides()
    {
        var matrix = new DomMatrix(1, 2, 3, 4, 5, 6);
        Assert.Equal("matrix(-1, -2, 3, 4, 5, 6)", matrix.FlipX().ToString());
        Assert.Equal("matrix(1, 2, -3, -4, 5, 6)", matrix.FlipY().ToString());
    }

    [Fact]
    public void AnInverseRestoresThePoints()
    {
        AssertEqual(DomMatrix.Identity.Translate(-10, 20.5, -30.5), DomMatrix.Identity.Translate(10, -20.5, 30.5).Invert());
        AssertEqual(DomMatrix.Identity.Scale(0.25, -2), DomMatrix.Identity.Scale(4, -0.5).Invert());
        AssertEqual(DomMatrix.Identity.Scale(0.25, -2, 0.5), DomMatrix.Identity.Scale(4, -0.5, 2).Invert());

        var matrix = DomMatrix.Identity
            .RotateAroundAxis(0, 0, 1, -30)
            .Scale(10, -0.5, 2.5)
            .RotateAroundAxis(0, 1, 0, 10)
            .Translate(10, -20.5, 30.5)
            .RotateAroundAxis(1, 0, 0, 20);
        var expected = DomMatrix.Identity
            .RotateAroundAxis(1, 0, 0, -20)
            .Translate(-10, 20.5, -30.5)
            .RotateAroundAxis(0, 1, 0, -10)
            .Scale(0.1, -2, 0.4)
            .RotateAroundAxis(0, 0, 1, 30);
        AssertEqual(expected, matrix.Invert());
    }

    [Fact]
    public void AnInverseStaysInThePlane()
    {
        for (var angle = 0; angle < 180; angle += 2)
        {
            Assert.True(DomMatrix.Identity.Rotate(angle).Invert().Is2D);
        }
    }

    [Fact]
    public void SomeMatricesDoNotHaveAnInverse()
    {
        foreach (var matrix in new[] { new DomMatrix(0, 0, 0, 1, 0, 0), DomMatrix.Identity.Scale(1, 1, 0) })
        {
            var inverse = matrix.Invert();
            Assert.False(inverse.Is2D);
            Assert.False(inverse.IsIdentity);
            Assert.All(inverse.ToImmutableArray(), value => Assert.True(double.IsNaN(value)));
        }
    }

    private static void AssertEqual(DomMatrix expected, DomMatrix actual)
    {
        Assert.Equal(expected.Is2D, actual.Is2D);
        foreach (var (expectedValue, actualValue) in expected.ToImmutableArray().Zip(actual.ToImmutableArray()))
        {
            Assert.Equal(expectedValue, actualValue, Precision);
        }
    }
}
