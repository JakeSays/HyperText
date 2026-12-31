using System;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Backgrounds;

// The colors of gradients that need more than two usual stops
public sealed class GradientTests
{
    [Theory]
    // The missing part of a color comes from its neighbor, also if the space for the transition is
    // another one.
    [InlineData("linear-gradient(90deg in srgb, rgb(none 255 none), yellow)", "linear-gradient(yellow, yellow)")]
    [InlineData("linear-gradient(90deg in oklch, oklch(0.8 0.1 none), oklch(0.8 0.1 90))", "linear-gradient(oklch(0.8 0.1 90), oklch(0.8 0.1 90))")]
    // The word "none" is not possible in the old form of a color, so the usual space for the
    // transition is that of the new forms.
    [InlineData("linear-gradient(90deg, rgb(none 255 0), red)", "linear-gradient(90deg in oklab, lime, red)")]
    // If the transition is outside of the circle, only one of its colors is visible.
    [InlineData("conic-gradient(blue 150%, red 150%)", "linear-gradient(blue, blue)")]
    [InlineData("conic-gradient(blue -50%, red -50%)", "linear-gradient(red, red)")]
    [InlineData("repeating-conic-gradient(blue 50%, red 50%)", "linear-gradient(red, red)")]
    [InlineData("conic-gradient(red calc(90deg + 0%), blue 0)", "conic-gradient(red 25%, blue 25%)")]
    [InlineData("conic-gradient(red calc(45deg + 12.5%), blue 0)", "conic-gradient(red 90deg, blue 90deg)")]
    [InlineData("conic-gradient(red, calc(0deg + 100%), blue)", "linear-gradient(red, red)")]
    public void GradientsLookEqual(string first, string second)
    {
        Assert.Equal(DescribeColors(second), DescribeColors(first));
    }

    // The stop in the middle has two colors: one for each of its neighbors.
    [Fact]
    public void MissingPartSplitsStop()
    {
        using var page = new DrawnPage("""
            <div style="width: 100px; height: 10px; background: linear-gradient(90deg in srgb, red, color(srgb none 0 1), blue)"></div>
            """);

        Assert.Equal("rrrrrbbbbb", page.DescribeRow(0, 10));
    }

    // The part before the center of the circle still counts for the direction around the circle of
    // hues.
    [Fact]
    public void GradientStartsBeforeCenter()
    {
        using var page = new DrawnPage("""
            <div style="width: 100px; height: 10px; background: radial-gradient(circle 100px at 0 5px in hsl longer hue, red -100px, red)"></div>
            """);

        Assert.StartsWith("#00f", page.FindColor(0, 5), StringComparison.Ordinal);
        Assert.Equal("bbbbbbbrrr", page.DescribeRow(0, 10));
    }

    private static string DescribeColors(string gradient)
    {
        const int Distance = 7;
        const int Size = 100;
        using var page = new DrawnPage($"<div style='width: 100px; height: 100px; background: {gradient}'></div>");
        var colors = "";
        for (var x = 1; x < Size; x += Distance)
        {
            colors += page.FindColor(x, x) + " " + page.FindColor(x, Size - x) + "\n";
        }

        return colors;
    }
}
