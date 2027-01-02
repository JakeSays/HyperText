using System.Drawing;
using HyperText.Css.Colors;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssColorNamesTests
{
    [Theory]
    [InlineData("red", 0xFFFF0000)]
    [InlineData("RebeccaPurple", 0xFF663399)]
    [InlineData("lightgoldenrodyellow", 0xFFFAFAD2)]
    public void NamesHaveColors(string name, uint expected)
    {
        Assert.Equal(Color.FromArgb((int)expected), CssColorNames.FindColor(name));
    }

    // The letter "k" in the fifth name is the sign for kelvin.
    [Theory]
    [InlineData("")]
    [InlineData(" red")]
    [InlineData("currentcolor")]
    [InlineData("canvas")]
    [InlineData("pin\u212A")]
    [InlineData("bold")]
    [InlineData("lightgoldenrodyellows")]
    public void OtherWordsDoNotHaveAColor(string name)
    {
        Assert.Null(CssColorNames.FindColor(name));
    }
}
