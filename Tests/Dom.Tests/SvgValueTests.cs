using System;
using System.Collections.Immutable;
using HyperText.Dom.Geometry;
using HyperText.Dom.Svg;
using Xunit;

namespace HyperText.Dom.Tests;

// The types for the values of SVG attributes.
public sealed class SvgValueTests
{
    private const int Precision = 9;

    [Theory]
    [InlineData("10", "10")]
    [InlineData(" 1.5CM ", "1.5cm")]
    [InlineData("-.5%", "-0.5%")]
    [InlineData("+2e2px", "200px")]
    [InlineData("1em", "1em")]
    [InlineData("1ex", "1ex")]
    [InlineData("1e1em", "10em")]
    [InlineData("3dvmin", "3dvmin")]
    [InlineData("1Q", "1q")]
    [InlineData("5.", null)]
    [InlineData("", null)]
    [InlineData("10 px", null)]
    [InlineData("10xx", null)]
    [InlineData("10 20", null)]
    [InlineData("1e999", null)]
    [InlineData("--1", null)]
    public void ALengthHasAUnit(string text, string? expected)
    {
        Assert.Equal(expected, SvgLength.Parse(text)?.ToString());
    }

    [Theory]
    [InlineData("1in", 96)]
    [InlineData("2.54cm", 96)]
    [InlineData("25.4mm", 96)]
    [InlineData("101.6q", 96)]
    [InlineData("72pt", 96)]
    [InlineData("6pc", 96)]
    [InlineData("5", 5)]
    [InlineData("5px", 5)]
    public void AbsoluteUnitsHaveAFixedSize(string text, double expected)
    {
        Assert.Equal(expected, SvgLength.Parse(text)!.Value.Pixels!.Value, Precision);
    }

    [Fact]
    public void ALengthCanChangeItsUnit()
    {
        Assert.Equal("72pt", new SvgLength(1, LengthUnit.Inch).ConvertTo(LengthUnit.Point).ToString());
        Assert.Equal("2em", new SvgLength(2, LengthUnit.Em).ConvertTo(LengthUnit.Em).ToString());
        Assert.Null(new SvgLength(2, LengthUnit.Em).ConvertTo(LengthUnit.Pixel));
        Assert.Null(new SvgLength(2).ConvertTo(LengthUnit.Percentage));
        Assert.Null(new SvgLength(2, LengthUnit.Percentage).Pixels);
        Assert.NotEqual(new SvgLength(2), new SvgLength(2, LengthUnit.Pixel));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SvgLength(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SvgLength(1, (LengthUnit)1000));
    }

    [Theory]
    [InlineData("90", 90, "90")]
    [InlineData(" 90DEG ", 90, "90deg")]
    [InlineData("100grad", 90, "100grad")]
    [InlineData("0.25turn", 90, "0.25turn")]
    [InlineData("0rad", 0, "0rad")]
    public void AnAngleHasAUnit(string text, double degrees, string expected)
    {
        var angle = SvgAngle.Parse(text)!.Value;
        Assert.Equal(degrees, angle.Degrees, Precision);
        Assert.Equal(expected, angle.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("auto")]
    [InlineData("90 deg")]
    [InlineData("90px")]
    public void OtherTextsAreNotAnAngle(string text)
    {
        Assert.Null(SvgAngle.Parse(text));
    }

    [Fact]
    public void AnAngleCanChangeItsUnit()
    {
        Assert.Equal("200grad", new SvgAngle(180).ConvertTo(AngleUnit.Gradian).ToString());
        Assert.Equal(Math.PI, new SvgAngle(0.5, AngleUnit.Turn).ConvertTo(AngleUnit.Radian).Number, Precision);
        Assert.Equal(double.MaxValue, new SvgAngle(double.MaxValue, AngleUnit.Turn).ConvertTo(AngleUnit.Degree).Number);
    }

    [Theory]
    [InlineData("none", "none")]
    [InlineData("xMidYMid", "xMidYMid")]
    [InlineData(" xMinYMax  slice ", "xMinYMax slice")]
    [InlineData("xMaxYMin meet", "xMaxYMin")]
    [InlineData("none slice", "none slice")]
    [InlineData("xmidymid", null)]
    [InlineData("meet", null)]
    [InlineData("xMidYMid other", null)]
    [InlineData("xMidYMid meet meet", null)]
    [InlineData("", null)]
    public void AnAspectRatioConsistsOfKeywords(string text, string? expected)
    {
        Assert.Equal(expected, SvgAspectRatio.Parse(text)?.ToString());
    }

    [Theory]
    [InlineData("", "")]
    [InlineData(" translate(10) ", "translate(10 0)")]
    [InlineData("translate(10,20)rotate(45)", "translate(10 20) rotate(45)")]
    [InlineData("scale(2) , scale ( 2 3 )", "scale(2 2) scale(2 3)")]
    [InlineData("rotate(45 10-10)", "rotate(45 10 -10)")]
    [InlineData("skewX(1) skewY(2)", "skewX(1) skewY(2)")]
    [InlineData("matrix(1 2 3 4 5 6)", "matrix(1 2 3 4 5 6)")]
    [InlineData("translate(10", null)]
    [InlineData("translate(10,)", null)]
    [InlineData("translate(,10)", null)]
    [InlineData("translate()", null)]
    [InlineData("translate(1 2 3)", null)]
    [InlineData("rotate(1 2)", null)]
    [InlineData("rotate(45deg)", null)]
    [InlineData("Scale(2)", null)]
    [InlineData("scale(2),", null)]
    [InlineData("scale(2),,scale(2)", null)]
    [InlineData("none", null)]
    public void ATransformationIsAFunction(string text, string? expected)
    {
        var actual = SvgTransform.ParseList(text) is { } transforms
            ? string.Join(' ', transforms)
            : null;
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ATransformationKnowsItsMatrix()
    {
        var rotation = SvgTransform.CreateRotation(90, new(10, 10));
        Assert.Equal(SvgTransformKind.Rotation, rotation.Kind);
        Assert.Equal(90, rotation.Angle);
        Assert.Equal(new DomPoint(10, 10), rotation.Center);
        Assert.Equal("matrix(0, 1, -1, 0, 20, 0)", rotation.Matrix.ToString());
        Assert.Throws<ArgumentException>(() => SvgTransform.CreateFromMatrix(DomMatrix.Identity.Translate(0, 0, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => SvgTransform.CreateScaling(double.NaN));
    }

    [Fact]
    public void SeveralTransformationsBecomeOne()
    {
        Assert.Null(SvgTransform.Combine([]));
        var transforms = SvgTransform.ParseList("translate(10 20) scale(2) translate(1 1)")!.Value;
        Assert.Equal("matrix(2 0 0 2 12 22)", SvgTransform.Combine(transforms)!.ToString());
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("M10 20", "M 10 20")]
    [InlineData("M10-20.5.5L1e1,3", "M 10 -20.5")]
    [InlineData("M 0 0 10 10 20 20", "M 0 0 L 10 10 L 20 20")]
    [InlineData("m0,0,10,10", "m 0 0 l 10 10")]
    [InlineData("M0 0h1 2V3", "M 0 0 h 1 h 2 V 3")]
    [InlineData("M0 0a10 10 0 0110 10", "M 0 0 a 10 10 0 0 1 10 10")]
    [InlineData("M0 0a10 10 0 1 1 1 1 5 5 0 001 1", "M 0 0 a 10 10 0 1 1 1 1 a 5 5 0 0 0 1 1")]
    [InlineData("M0 0a10 10 0 2 1 1 1", "M 0 0")]
    [InlineData("M0 0zM1 1Z", "M 0 0 Z M 1 1 Z")]
    [InlineData("M0 0z 5", "M 0 0 Z")]
    [InlineData("M\f0\t0\nL\r1 1", "M 0 0 L 1 1")]
    [InlineData("M 10 20 L", "M 10 20")]
    [InlineData("M 10 20 L 5", "M 10 20")]
    [InlineData("M 10 20 X 5 5 L 1 1", "M 10 20")]
    [InlineData("M 10 1e+", "")]
    [InlineData("M 1e2-1E2 L 1e 5", "M 100 -100")]
    [InlineData("M 10 20, L 5 5", "M 10 20")]
    [InlineData("M 1. 2", "")]
    [InlineData("L 10 10", "")]
    [InlineData("Z", "")]
    public void APathEndsAtTheFirstError(string text, string expected)
    {
        Assert.Equal(expected, string.Join(' ', SvgPathSegment.ParseList(text)));
    }

    [Fact]
    public void ACommandHasTheRightNumbers()
    {
        Assert.Equal("A 25 25 0 1 1 50 50", new SvgPathSegment('A', [25, 25, 0, 2, 5, 50, 50]).ToString());
        Assert.Equal(new SvgPathSegment('L', [1, 2]), new SvgPathSegment('L', [1, 2]));
        Assert.NotEqual(new SvgPathSegment('L', [1, 2]), new SvgPathSegment('l', [1, 2]));
        Assert.True(new SvgPathSegment('l', [1, 2]).IsRelative);
        Assert.Throws<ArgumentException>(() => new SvgPathSegment('X', []));
        Assert.Throws<ArgumentException>(() => new SvgPathSegment('L', [10]));
        Assert.Throws<ArgumentException>(() => new SvgPathSegment('L', [10, 10, 20, 20]));
        Assert.Throws<ArgumentException>(() => new SvgPathSegment('Z', [1, 2]));
        Assert.Throws<ArgumentException>(() => new SvgPathSegment('L', [double.PositiveInfinity, 10]));
    }

    // The default value of the array type is not an empty list.
    [Fact]
    public void ACommandNeedsAList()
    {
        Assert.Throws<ArgumentException>(() => new SvgPathSegment('L', default(ImmutableArray<double>)));
    }
}
