using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class HtmlDimensionParserTests
{
    // The cases of Blink's unit tests and of the Web Platform Tests.
    [Theory]
    [InlineData("200", 200)]
    [InlineData("1007", 1007)]
    [InlineData("   00523   ", 523)]
    [InlineData(" \t\f\r\n10", 10)]
    [InlineData("200.25", 200.25)]
    [InlineData("10.50", 10.5)]
    [InlineData("200.", 200)]
    [InlineData("200in", 200)]
    [InlineData("200.25in", 200.25)]
    [InlineData("200 %", 200)]
    [InlineData("200 abc", 200)]
    [InlineData("20.25e2", 20.25)]
    [InlineData("10e10", 10)]
    [InlineData("0", 0)]
    [InlineData("0px", 0)]
    [InlineData("1.2.3", 1.2)]
    [InlineData("10 *", 10)]
    public void NumbersArePixels(string text, double expected)
    {
        CheckDimension(text, expected, HtmlDimensionUnit.Pixels);
    }

    [Theory]
    [InlineData("200%", 200)]
    [InlineData("200%abc", 200)]
    [InlineData("200.25%", 200.25)]
    [InlineData("200.%", 200)]
    [InlineData("0%", 0)]
    public void APercentSignChangesTheUnit(string text, double expected)
    {
        CheckDimension(text, expected, HtmlDimensionUnit.Percent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("     ")]
    [InlineData("-0")]
    [InlineData("-0%")]
    [InlineData("-200")]
    [InlineData("   -200")]
    [InlineData("+-200")]
    [InlineData("-+200")]
    [InlineData("+200")]
    [InlineData("   +200.25%abc")]
    [InlineData(".")]
    [InlineData(".%")]
    [InlineData(".x")]
    [InlineData(".5")]
    [InlineData(".5%")]
    [InlineData("auto")]
    [InlineData("10*")]
    [InlineData("10.5*")]
    [InlineData("\v10")]
    [InlineData("\u00A010")]
    [InlineData("\u0661\u0660")]
    public void OtherValuesHaveNoEffect(string text)
    {
        Assert.False(HtmlDimensionParser.Parse(text, out _));
    }

    [Fact]
    public void AHugeNumberIsFinite()
    {
        CheckDimension(new string('9', 100_000), double.MaxValue, HtmlDimensionUnit.Pixels);
        CheckDimension("1." + new string('0', 100_000) + "%", 1, HtmlDimensionUnit.Percent);
    }

    private static void CheckDimension(string text, double expectedValue, HtmlDimensionUnit expectedUnit)
    {
        Assert.True(HtmlDimensionParser.Parse(text, out var dimension));
        Assert.Equal(expectedValue, dimension.Value);
        Assert.Equal(expectedUnit, dimension.Unit);
    }
}
