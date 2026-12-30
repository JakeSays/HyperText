using System.Globalization;
using System.Linq;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class HtmlDimensionListParserTests
{
    // The cases of Blink's unit tests, and a few more.
    [Theory]
    [InlineData("", "")]
    [InlineData(" \t", "0*")]
    [InlineData(" \t%", "0%")]
    [InlineData("\t *", "0*")]
    [InlineData("10", "10")]
    [InlineData("50  %", "50%")]
    [InlineData("25*", "25*")]
    [InlineData("10.054", "10.054")]
    [InlineData("\t \t 10", "10")]
    [InlineData(" \r25*", "25*")]
    [InlineData("\n 25%", "25%")]
    [InlineData("10.054%", "10.054%")]
    [InlineData("10.054*", "10.054*")]
    [InlineData("1\n0 .025%", "1")]
    [InlineData("10.  0 25%", "10.025%")]
    [InlineData("10.05\r25%", "10.0525%")]
    [InlineData("10,", "10")]
    [InlineData("10*,25 %", "10*|25%")]
    [InlineData("10 *   ,\t25 , 10.05\n5%", "10*|25|10.055%")]
    [InlineData("*,,1", "0*|0*|1")]
    [InlineData(",", "")]
    [InlineData("a,-5", "0|0")]
    [InlineData("4294967295,4294967296", "4294967295|0*")]
    [InlineData("33.33333333333%", "0*")]
    [InlineData("33.3333333333%", "33.3333333333%")]
    public void EveryPartHasASize(string text, string expected)
    {
        var dimensions = HtmlDimensionListParser.Parse(text);
        Assert.Equal(expected, string.Join('|', dimensions.Select(Describe)));
    }

    private static string Describe(HtmlDimension dimension)
    {
        var unit = dimension.Unit switch
        {
            HtmlDimensionUnit.Pixels => "",
            HtmlDimensionUnit.Percent => "%",
            HtmlDimensionUnit.Share => "*",
            _ => "?",
        };
        return dimension.Value.ToString(CultureInfo.InvariantCulture) + unit;
    }
}
