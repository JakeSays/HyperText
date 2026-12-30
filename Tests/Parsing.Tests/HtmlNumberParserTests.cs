using System.Globalization;
using System.Linq;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class HtmlNumberParserTests
{
    [Theory]
    [InlineData("1", 1)]
    [InlineData(" \t+1.5e2x", 150)]
    [InlineData("-.5", -0.5)]
    [InlineData("1.", 1)]
    [InlineData("1e", 1)]
    [InlineData("1e+", 1)]
    [InlineData("-0", 0)]
    [InlineData("1e-999", 0)]
    public void ANumberCanHaveAFractionAndAnExponent(string text, double expected)
    {
        Assert.True(HtmlNumberParser.Parse(text, out var value));
        Assert.Equal(expected, value);
        Assert.False(double.IsNegative(value) && value == 0);
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("-")]
    [InlineData("e5")]
    [InlineData("x1")]
    [InlineData("\u00A01")]
    [InlineData("1e999")]
    [InlineData("Infinity")]
    [InlineData("NaN")]
    public void OtherTextIsIgnored(string text)
    {
        Assert.False(HtmlNumberParser.Parse(text, out var value));
        Assert.Equal(0, value);
    }

    [Theory]
    [InlineData("1.5", true)]
    [InlineData("-1e3", true)]
    [InlineData(".5", true)]
    [InlineData("+1", false)]
    [InlineData("1.", false)]
    [InlineData(" 1", false)]
    [InlineData("1 ", false)]
    [InlineData("1px", false)]
    [InlineData("", false)]
    public void AStrictNumberHasNothingAroundIt(string text, bool isValid)
    {
        Assert.Equal(isValid, HtmlNumberParser.ParseStrict(text, out _));
    }

    // The first rows follow the browser tests for image maps.
    [Theory]
    [InlineData("0,0,50,50", "0|0|50|50")]
    [InlineData("0;0,,;50\t\n\f\r50", "0|0|50|50")]
    [InlineData("1.4,1.6, -5 .5", "1.4|1.6|-5|0.5")]
    [InlineData("A,1", "0|1")]
    [InlineData("A1,B-2,+3", "1|-2|3")]
    [InlineData("1A2,3", "1|3")]
    [InlineData("-,.,1", "0|0|1")]
    [InlineData("  ", "")]
    [InlineData("", "")]
    public void AListKeepsThePlacesOfItsNumbers(string text, string expected)
    {
        var numbers = HtmlNumberParser.ParseList(text);
        Assert.Equal(expected, string.Join('|', numbers.Select(number => number.ToString(CultureInfo.InvariantCulture))));
    }
}
