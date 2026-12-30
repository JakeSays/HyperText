using Xunit;

namespace HyperText.Dom.Tests;

public sealed class NumberRulesTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("a1", null)]
    [InlineData("-", null)]
    [InlineData("+-1", null)]
    [InlineData("\u00A01", null)]
    [InlineData("7", 7L)]
    [InlineData(" \t\n\f\r7", 7L)]
    [InlineData("+7", 7L)]
    [InlineData("-7px", -7L)]
    [InlineData("007.9", 7L)]
    [InlineData("99999999999999999999999", 4294967295L)]
    public void AnIntegerCanHaveTextAroundIt(string? text, long? expected)
    {
        Assert.Equal(expected, NumberRules.ParseInteger(text));
        var expectedNonNegative = expected < 0
            ? null
            : expected;
        Assert.Equal(expectedNonNegative, NumberRules.ParseNonNegativeInteger(text));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(".", null)]
    [InlineData(".e1", null)]
    [InlineData("e1", null)]
    [InlineData("Infinity", null)]
    [InlineData("1e400", null)]
    [InlineData(" 1.5", 1.5)]
    [InlineData("+.5", 0.5)]
    [InlineData("-.5x", -0.5)]
    [InlineData("5.", 5.0)]
    [InlineData("5.e3", 5000.0)]
    [InlineData("5.5.5", 5.5)]
    [InlineData("1e2", 100.0)]
    [InlineData("1E-2", 0.01)]
    [InlineData("1e+", 1.0)]
    [InlineData("1ex", 1.0)]
    [InlineData("1e-400", 0.0)]
    public void ANumberCanHaveAFractionAndAnExponent(string? text, double? expected)
    {
        Assert.Equal(expected, NumberRules.ParseNumber(text));
    }

    // The results are those of String() in JavaScript.
    [Theory]
    [InlineData(0.0, "0")]
    [InlineData(1.0, "1")]
    [InlineData(-1.5, "-1.5")]
    [InlineData(100.0, "100")]
    [InlineData(123456.789, "123456.789")]
    [InlineData(0.1, "0.1")]
    [InlineData(0.000001, "0.000001")]
    [InlineData(0.00000123, "0.00000123")]
    [InlineData(0.0000001, "1e-7")]
    [InlineData(0.000000123, "1.23e-7")]
    [InlineData(123456789012345680000.0, "123456789012345680000")]
    [InlineData(1e21, "1e+21")]
    [InlineData(1.25e25, "1.25e+25")]
    [InlineData(1.7976931348623157e308, "1.7976931348623157e+308")]
    [InlineData(5e-324, "5e-324")]
    [InlineData(double.NaN, "NaN")]
    [InlineData(double.NegativeInfinity, "-Infinity")]
    public void ANumberHasTheSameTextAsInBrowsers(double number, string expected)
    {
        Assert.Equal(expected, NumberRules.Format(number));
    }
}
