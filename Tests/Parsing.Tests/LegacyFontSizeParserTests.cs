using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class LegacyFontSizeParserTests
{
    [Theory]
    [InlineData("1", 1)]
    [InlineData("7", 7)]
    [InlineData("0", 1)]
    [InlineData("8", 7)]
    [InlineData("100", 7)]
    [InlineData("+0", 3)]
    [InlineData("+1", 4)]
    [InlineData("+4", 7)]
    [InlineData("+5", 7)]
    [InlineData("+2147483647", 7)]
    [InlineData("-1", 2)]
    [InlineData("-2", 1)]
    [InlineData("-3", 1)]
    [InlineData("-2147483647", 1)]
    [InlineData(" \t\n\f\r5", 5)]
    [InlineData("4pt", 4)]
    [InlineData("2.9", 2)]
    [InlineData("003", 3)]
    public void SizesAreParsed(string text, int expected)
    {
        Assert.True(LegacyFontSizeParser.Parse(text, out var size));
        Assert.Equal(expected, size);
    }

    // The standard would use the largest size. Chromium uses zero for a number that is too large
    // for an integer.
    [Theory]
    [InlineData("2147483648", 1)]
    [InlineData("+2147483648", 3)]
    [InlineData("-99999999999999999999", 3)]
    public void AHugeNumberCountsAsZero(string text, int expected)
    {
        Assert.True(LegacyFontSizeParser.Parse(text, out var size));
        Assert.Equal(expected, size);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("+")]
    [InlineData("-")]
    [InlineData("+ 1")]
    [InlineData("+-1")]
    [InlineData("large")]
    [InlineData(".5")]
    [InlineData("\v5")]
    public void OtherValuesHaveNoEffect(string text)
    {
        Assert.False(LegacyFontSizeParser.Parse(text, out _));
    }
}
