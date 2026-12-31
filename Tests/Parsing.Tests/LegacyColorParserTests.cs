using System;
using System.Linq;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class LegacyColorParserTests
{
    // A character outside of the basic plane counts as two zeros.
    private const string WideCharacter = "\U000BFFFF";

    // The cases of Blink's test page for legacy colors.
    [Theory]
    [InlineData("red", "#FF0000")]
    [InlineData(" red ", "#FF0000")]
    [InlineData("#f00", "#FF0000")]
    [InlineData(" #f00 ", "#FF0000")]
    [InlineData("#ff0000", "#FF0000")]
    [InlineData(" #ff0000 ", "#FF0000")]
    [InlineData("#fzz", "#0F0000")]
    [InlineData("#ffzzzz", "#FF0000")]
    [InlineData("f00", "#0F0000")]
    [InlineData("ff0000", "#FF0000")]
    [InlineData("#00000000", "#000000")]
    [InlineData("foo", "#0F0000")]
    [InlineData("cheese", "#C0EE0E")]
    [InlineData("ff" + WideCharacter + "ff", "#FF00FF")]
    [InlineData("f" + WideCharacter + "f", "#F00F00")]
    [InlineData("rgb(255, 0, 0)", "#005500")]
    [InlineData("rgba(255,255,255,50%)", "#005055")]
    [InlineData("hsl(180,100%,50%)", "#000150")]
    [InlineData("hsla(180,100%,50%,50%)", "#001005")]
    [InlineData("currentColor", "#C0E000")]
    [InlineData("550000001155000000115500000011", "#111111")]
    [InlineData("550000000155000000015500000001", "#010101")]
    [InlineData("550000000055000000005500000000", "#000000")]
    [InlineData("550020001155000000115500000011", "#200000")]
    [InlineData("#", "#000000")]
    [InlineData("#5", "#050000")]
    [InlineData("#55", "#050500")]
    [InlineData("#555", "#555555")]
    [InlineData("#5555", "#555500")]
    [InlineData("#55555", "#555550")]
    [InlineData("#555555", "#555555")]
    [InlineData("#5555555", "#555550")]
    [InlineData("#55555555", "#555555")]
    [InlineData("5", "#050000")]
    [InlineData("55", "#050500")]
    [InlineData("555", "#050505")]
    [InlineData("5555", "#555500")]
    [InlineData("55555", "#555550")]
    [InlineData("555555", "#555555")]
    [InlineData("5555555", "#555550")]
    [InlineData("55555555", "#555555")]
    [InlineData(" ", "#000000")]
    [InlineData(" ffffff ", "#FFFFFF")]
    public void AnyTextIsAColor(string text, string expected)
    {
        CheckColor(text, expected);
    }

    [Theory]
    [InlineData("LightGoldenrodYellow", "#FAFAD2")]
    [InlineData("rebeccapurple", "#663399")]
    [InlineData("gray", "#808080")]
    [InlineData("violetred", "#D02090")]
    [InlineData("lightslateblue", "#8470FF")]
    [InlineData("chucknorris", "#C00000")]
    [InlineData("\vred\u3000", "#FF0000")]
    [InlineData("\u00A0red", "#00ED00")]
    [InlineData("\u212Ahaki", "#00A000")]
    public void NamesAreRecognized(string text, string expected)
    {
        CheckColor(text, expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("transparent")]
    [InlineData(" Transparent ")]
    public void SomeValuesHaveNoEffect(string text)
    {
        Assert.False(LegacyColorParser.Parse(text, out _));
    }

    // Digits after the first 128 are ignored. The number sign does not count as one of them in
    // Chromium.
    [Fact]
    public void OnlyTheStartOfALongTextCounts()
    {
        CheckColor(new string('f', 128) + "000000", "#FFFFFF");
        CheckColor(string.Concat(Enumerable.Repeat(WideCharacter, 64)) + "ffffff", "#000000");
        CheckColor("#" + new string('0', 127) + "f", "#0000F0");
        CheckColor("#" + new string('0', 128) + "f", "#000000");
        CheckColor(new string('f', 1_000_000), "#FFFFFF");
    }

    [Fact]
    public void AnyTextIsParsed()
    {
        const string Characters = "0123456789abcdefABCDEF#xyz \t\u00A0\uD800\uDC00";
        var random = new Random(1);
        for (var i = 0; i < 100_000; i++)
        {
            var text = new string(random.GetItems(Characters.AsSpan(), random.Next(1, 40)));
            Assert.True(LegacyColorParser.Parse(text, out _), text);
        }
    }

    private static void CheckColor(string text, string expected)
    {
        Assert.True(LegacyColorParser.Parse(text, out var color));
        Assert.Equal(expected, color.ToString());
    }
}
