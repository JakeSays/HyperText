using System;
using System.Globalization;
using System.Linq;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class ImageCandidateTests
{
    private const float BoxWidth = 100;

    [Theory]
    [InlineData("a", "a")]
    [InlineData("a 2x, b 1.5x", "a 2x|b 1.5x")]
    [InlineData("a 100w, b 200w 50h", "a 100w|b 200w 50h")]
    [InlineData("a, b", "a|b")]
    [InlineData("a,b", "a,b")]
    [InlineData(" , ,a,, , b\t2x\n,c", "a|b 2x|c")]
    [InlineData("a 1x 2x, b 3x", "b 3x")]
    [InlineData("a 1x 2w, b 5q, c 0w, d -1x, e +1x, f 5h, g x, h", "h")]
    [InlineData("a (1x, 2x), b", "b")]
    [InlineData("a 0x", "a 0x")]
    [InlineData("a 1e1x", "a 10x")]
    [InlineData("a 99999999999w", "")]
    [InlineData("", "")]
    public void TheListContainsUrlsAndDescriptors(string text, string expected)
    {
        var candidates = SourceSetParser.Parse(text);
        Assert.Equal(expected, string.Join('|', candidates.Select(Describe)));
    }

    [Theory]
    [InlineData("s", null, 1, "s")]
    [InlineData("s", "a 2x", 1, "s")]
    [InlineData("s", "a 2x", 1.5, "a")]
    [InlineData("s", "a 2x, b 3x", 5, "b")]
    [InlineData("s", "a 1x", 1, "a")]
    [InlineData(null, "a 50w, b 100w, c 200w", 1, "b")]
    [InlineData("s", "a 150w", 5, "a")]
    [InlineData("s", "", 1, "s")]
    [InlineData("s", "a 2x, data:x 3x", 1, "data:x")]
    [InlineData("s", "a 2x, loaded 3x, b 4x", 1, "loaded")]
    [InlineData(null, null, 1, null)]
    [InlineData("", "", 1, null)]
    public void TheFirstImageWithEnoughPixelsWins(string? source, string? sourceSet, float scale, string? expected)
    {
        var selector = new ImageCandidateSelector(scale, url => url is "loaded");
        var box = new ImageBox(BoxWidth);
        Assert.Equal(expected, selector.Select(source, sourceSet, box)?.Url);
    }

    // An image of 400 by 100 pixels in a box of 100 by 50.
    [Theory]
    [InlineData("Fill", 100)]
    [InlineData("None", 100)]
    [InlineData("Contain", 100)]
    [InlineData("ScaleDown", 100)]
    [InlineData("Cover", 200)]
    public void TheFitDecidesTheDisplayedWidth(string fit, float expected)
    {
        var box = new ImageBox(BoxWidth, 50, Enum.Parse<ObjectFit>(fit), 1);
        var candidate = new ImageCandidate("a", 400, 100, null);
        Assert.Equal(expected, box.GetDisplayedWidth(candidate));
    }

    [Theory]
    [InlineData(1f, 50)]
    [InlineData(null, 100)]
    public void WithoutAHeightTheRatioOfTheElementCounts(float? ratio, float expected)
    {
        var box = new ImageBox(BoxWidth, 50, ObjectFit.Contain, ratio);
        var candidate = new ImageCandidate("a", 400, null, null);
        Assert.Equal(expected, box.GetDisplayedWidth(candidate));
    }

    private static string Describe(ImageCandidate candidate)
    {
        var width = candidate.Width is { } widthValue
            ? $" {widthValue}w"
            : "";
        var height = candidate.Height is { } heightValue
            ? $" {heightValue}h"
            : "";
        var density = candidate.Density is { } densityValue
            ? $" {densityValue.ToString(CultureInfo.InvariantCulture)}x"
            : "";
        return candidate.Url + width + height + density;
    }
}
