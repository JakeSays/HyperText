using System.Numerics;
using HyperText.Css.Colors;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssColorTests
{
    [Theory]
    [InlineData("abc", "rgb(170, 187, 204)")]
    [InlineData("abcd", "rgba(170, 187, 204, 0.867)")]
    [InlineData("12345678", "rgba(18, 52, 86, 0.47)")]
    [InlineData("FF0000", "rgb(255, 0, 0)")]
    [InlineData("", null)]
    [InlineData("ab", null)]
    [InlineData("abcde", null)]
    [InlineData("abg", null)]
    [InlineData("123456789", null)]
    public void ReadsHexadecimalDigits(string digits, string? expected)
    {
        Assert.Equal(expected, CssColor.FindHexadecimal(digits)?.ToString());
    }

    // The reference values are those of the color conversions in CSS Color 4 for the color
    // "rebeccapurple" and others.
    [Theory]
    [InlineData((int)CssColorSpace.SrgbLinear, 0.13287, 0.0331, 0.31855)]
    [InlineData((int)CssColorSpace.Lab, 32.393, 38.429, -47.691)]
    [InlineData((int)CssColorSpace.Lch, 32.393, 61.246, 308.862)]
    [InlineData((int)CssColorSpace.Oklab, 0.44027, 0.08818, -0.13386)]
    [InlineData((int)CssColorSpace.Oklch, 0.44027, 0.1603, 303.373)]
    [InlineData((int)CssColorSpace.Hsl, 270, 0.5, 0.4)]
    [InlineData((int)CssColorSpace.Hwb, 270, 0.2, 0.4)]
    [InlineData((int)CssColorSpace.XyzD65, 0.12413, 0.07492, 0.3093)]
    public void ConvertsToOtherSpaces(int space, double first, double second, double third)
    {
        var color = CssColor.CreateFromBytes(0xFF663399).ConvertTo((CssColorSpace)space);

        AssertClose(first, color.Channels.X);
        AssertClose(second, color.Channels.Y);
        AssertClose(third, color.Channels.Z);
    }

    // The references have a limited count of digits.
    private static void AssertClose(double expected, float actual)
    {
        Assert.Equal(expected, actual, double.Max(double.Abs(expected) * 0.002, 0.0005));
    }

    [Fact]
    public void ConversionBackResultsInSameColor()
    {
        var original = CssColor.CreateFromBytes(0xFF1E90FF);
        foreach (var space in (CssColorSpace[])[CssColorSpace.Lab, CssColorSpace.Oklch, CssColorSpace.DisplayP3, CssColorSpace.Rec2020, CssColorSpace.ProphotoRgb])
        {
            var difference = Vector3.Distance(original.ToSrgb(), original.ConvertTo(space).ToSrgb());

            Assert.InRange(difference, 0, 0.002f);
        }
    }

    [Theory]
    [InlineData((int)CssHueInterpolation.Shorter, 0)]
    [InlineData((int)CssHueInterpolation.Longer, 180)]
    public void HueHasTwoDirections(int hue, double expected)
    {
        var first = CssColor.Create(CssColorSpace.Hsl, 350, 1, 0.5, 1);
        var second = CssColor.Create(CssColorSpace.Hsl, 10, 1, 0.5, 1);
        var method = new CssColorInterpolation(CssColorSpace.Hsl, (CssHueInterpolation)hue);
        var middle = CssColor.Interpolate(method, first, second, 0.5f);

        Assert.Equal(expected, CssColorConversion.NormalizeHue(middle.Channels.X), 0.01);
    }

    [Fact]
    public void MissingPartComesFromOtherColor()
    {
        var first = CssColor.Create(CssColorSpace.Oklch, 0.5, 0.1, null, 1);
        var second = CssColor.Create(CssColorSpace.Oklch, 0.7, 0.1, 120, 1);
        var method = new CssColorInterpolation(CssColorSpace.Oklch, CssHueInterpolation.Shorter);
        var middle = CssColor.Interpolate(method, first, second, 0.5f);

        Assert.Equal(120, middle.Channels.Z, 0.01);
        Assert.Equal(0.6, middle.Channels.X, 0.001);
    }

    [Fact]
    public void TransparentColorDoesNotChangeOtherOne()
    {
        // The channels are multiplied by the alpha value first, so that the middle is not darker.
        var red = CssColor.CreateFromBytes(0xFFFF0000);
        var transparent = CssColor.CreateFromBytes(0x00000000);
        var method = new CssColorInterpolation(CssColorSpace.Rgb, CssHueInterpolation.Shorter);
        var middle = CssColor.Interpolate(method, red, transparent, 0.5f);

        Assert.Equal(1, middle.ToSrgb().X, 0.01);
        Assert.Equal(0.5, middle.Alpha, 0.01);
    }
}
