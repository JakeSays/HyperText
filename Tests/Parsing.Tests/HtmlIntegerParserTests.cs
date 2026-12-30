using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class HtmlIntegerParserTests
{
    [Theory]
    [InlineData("2147483646", 2147483646)]
    [InlineData("2147483647", 2147483647)]
    [InlineData("-2147483647", -2147483647)]
    [InlineData("-2147483648", -2147483648)]
    [InlineData(" \t\n\f\r+5", 5)]
    [InlineData("-0", 0)]
    [InlineData("007px", 7)]
    [InlineData("1.9", 1)]
    [InlineData("3 4", 3)]
    public void IntegersAreParsed(string text, int expected)
    {
        Assert.True(HtmlIntegerParser.Parse(text, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("2147483648")]
    [InlineData("-2147483649")]
    [InlineData("99999999999999999999999999")]
    [InlineData("-99999999999999999999999999")]
    [InlineData("abc")]
    [InlineData("-")]
    [InlineData("+")]
    [InlineData("+-5")]
    [InlineData("- 5")]
    [InlineData(".5")]
    [InlineData("\v5")]
    [InlineData("\u0665")]
    public void OtherValuesAreNotIntegers(string text)
    {
        Assert.False(HtmlIntegerParser.Parse(text, out _));
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("+0", 0)]
    [InlineData("-0", 0)]
    [InlineData("-00x", 0)]
    [InlineData("2147483647", 2147483647)]
    [InlineData("4294967295", 4294967295)]
    [InlineData("0abc", 0)]
    [InlineData(" 0", 0)]
    [InlineData("1px", 1)]
    public void NonNegativeIntegersAreParsed(string text, uint expected)
    {
        Assert.True(HtmlIntegerParser.ParseNonNegative(text, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-1")]
    [InlineData("-01")]
    [InlineData("4294967296")]
    [InlineData("99999999999999999999999999")]
    [InlineData("abc")]
    [InlineData("  ")]
    [InlineData("-")]
    public void OtherValuesAreNotNonNegative(string text)
    {
        Assert.False(HtmlIntegerParser.ParseNonNegative(text, out _));
    }

    [Theory]
    [InlineData("0", 1)]
    [InlineData("-0", 1)]
    [InlineData("1", 1)]
    [InlineData("500", 500)]
    [InlineData("1000", 1000)]
    [InlineData("1001", 1000)]
    [InlineData("99999999999999999999999999", 1000)]
    public void AClampedNumberIsInTheRange(string text, int expected)
    {
        Assert.True(HtmlIntegerParser.ParseClamped(text, 1, 1000, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-5")]
    [InlineData("-99999999999999999999999999")]
    [InlineData("x")]
    public void AnInvalidNumberIsNotClamped(string text)
    {
        Assert.False(HtmlIntegerParser.ParseClamped(text, 1, 1000, out _));
    }
}
