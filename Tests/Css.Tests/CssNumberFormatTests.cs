using System.Text;
using HyperText.Css.Syntax;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssNumberFormatTests
{
    // The results are those of "%.6g" in C.
    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "1")]
    [InlineData(1.5, "1.5")]
    [InlineData(-2.25, "-2.25")]
    [InlineData(123456, "123456")]
    [InlineData(1234567, "1.23457e+06")]
    [InlineData(1e10, "1e+10")]
    [InlineData(1e100, "1e+100")]
    [InlineData(0.0001, "0.0001")]
    [InlineData(0.00001, "1e-05")]
    [InlineData(0.000123456789, "0.000123457")]
    [InlineData(33.333333333, "33.3333")]
    [InlineData(999999.5, "1e+06")]
    [InlineData(1234.125, "1234.12")]
    [InlineData(1234.375, "1234.38")]
    [InlineData(100000.5, "100000")]
    [InlineData(100001.5, "100002")]
    public void UsesFormatOfC(double number, string expected)
    {
        var output = new StringBuilder();
        CssNumberFormat.AppendGeneral(output, number, CssNumberFormat.UsualDigitCount);

        Assert.Equal(expected, output.ToString());
    }

    [Theory]
    [InlineData(1e10, "1.00000e+10")]
    [InlineData(0.0000001, "1.00000e-7")]
    [InlineData(0.00001, "0.00001")]
    [InlineData(1234.125, "1234.13")]
    [InlineData(0.5, "0.5")]
    public void KeepsZerosInFrontOfExponent(double number, string expected)
    {
        var output = new StringBuilder();
        CssNumberFormat.AppendRounded(output, number, CssNumberFormat.UsualDigitCount);

        Assert.Equal(expected, output.ToString());
    }

    [Theory]
    [InlineData(1e21, "1e+21")]
    [InlineData(1e20, "100000000000000000000")]
    [InlineData(0.1, "0.1")]
    [InlineData(1.0 / 3, "0.3333333333333333")]
    [InlineData(-1.5e-7, "-1.5e-7")]
    [InlineData(5e-324, "5e-324")]
    public void ShortestTextIsThatOfJavaScript(double number, string expected)
    {
        var output = new StringBuilder();
        CssNumberFormat.AppendShortest(output, number);

        Assert.Equal(expected, output.ToString());
    }
}
