using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class CaseTableTests
{
    [Theory]
    [InlineData("foreignobject", "foreignObject")]
    [InlineData("lineargradient", "linearGradient")]
    [InlineData("fegaussianblur", "feGaussianBlur")]
    [InlineData("altglyphdef", "altGlyphDef")]
    [InlineData("path", null)]
    [InlineData("foreignObject", null)]
    [InlineData("foreignobjects", null)]
    [InlineData("", null)]
    public void SvgElementsWithCapitalLettersAreFound(string name, string? expected)
    {
        Assert.Equal(expected, SvgElementCase.Find(name));
    }

    [Theory]
    [InlineData("viewbox", "viewBox")]
    [InlineData("preserveaspectratio", "preserveAspectRatio")]
    [InlineData("gradientunits", "gradientUnits")]
    [InlineData("width", null)]
    [InlineData("viewBox", null)]
    [InlineData("viewbo", null)]
    [InlineData("", null)]
    public void SvgAttributesWithCapitalLettersAreFound(string name, string? expected)
    {
        Assert.Equal(expected, SvgAttributeCase.Find(name));
    }
}
