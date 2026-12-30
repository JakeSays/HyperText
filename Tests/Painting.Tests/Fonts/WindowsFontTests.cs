using System;
using System.Linq;
using HyperText.Painting.Fonts;
using HyperText.Painting.Fonts.Windows;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

// The rules for fonts on Windows. They only need the names of the fonts, so these tests run on all systems.
public sealed class WindowsFontTests
{
    private static readonly FontTraits Regular = new(400, SKFontStyleWidth.Normal, false);

    // The families of a usual installation, as far as they matter here
    private static readonly string[] Installed =
    [
        "Arial",
        "Cambria Math",
        "Ebrima",
        "Malgun Gothic",
        "Microsoft JhengHei",
        "Microsoft YaHei",
        "Nirmala UI",
        "Segoe UI",
        "Segoe UI Emoji",
        "Segoe UI Symbol",
        "SimSun",
        "Tahoma",
        "Times New Roman",
        "Yu Gothic",
    ];

    [Theory]
    [InlineData("Segoe UI Light", "Segoe UI", 300, SKFontStyleWidth.Normal)]
    [InlineData("arial BLACK", "arial", 900, SKFontStyleWidth.Normal)]
    [InlineData("Arial Narrow", "Arial", 400, SKFontStyleWidth.Condensed)]
    [InlineData("Bahnschrift SemiBold Condensed", "Bahnschrift SemiBold", 400, SKFontStyleWidth.Condensed)]
    // These words are not at the end, or not in the list of Chrome.
    [InlineData("Light Segoe", null, 400, SKFontStyleWidth.Normal)]
    [InlineData("Arial Bold", null, 400, SKFontStyleWidth.Normal)]
    [InlineData("Segoe UI Semilight", null, 400, SKFontStyleWidth.Normal)]
    [InlineData("Light", null, 400, SKFontStyleWidth.Normal)]
    public void SuffixIsWeightOrWidth(string name, string? family, int weight, SKFontStyleWidth width)
    {
        var traits = Regular;
        Assert.Equal(family, FontNameSuffixes.Remove(name, ref traits));
        Assert.Equal(weight, traits.Weight);
        Assert.Equal(width, traits.Width);
    }

    [Theory]
    [InlineData("\u0628", "", "Tahoma")]
    [InlineData("\u0915", "", "Nirmala UI")]
    [InlineData("\u6F22", "", "Microsoft YaHei")]
    [InlineData("\u6F22", "ja", "Yu Gothic")]
    [InlineData("\u6F22", "ko", "Malgun Gothic")]
    [InlineData("\u6F22", "zh-TW", "Microsoft JhengHei")]
    [InlineData("\u304B", "", "Yu Gothic")]
    // Punctuation marks and Latin letters in the size of ideographs belong to the same font.
    [InlineData("\u3002", "", "Microsoft YaHei")]
    [InlineData("\uFF21", "ja", "Yu Gothic")]
    // Signs of all scripts
    [InlineData("\u2208", "", "Cambria Math")]
    [InlineData("\u2654", "", "Segoe UI Symbol")]
    [InlineData("\U0001F600", "", "Segoe UI Symbol")]
    [InlineData("\u00A9", "", "Segoe UI Symbol")]
    // Hardly any font has these ideographs.
    [InlineData("\U00020000", "", "SimSun-ExtB")]
    [InlineData("\U0002EBF1", "", "SimSun-ExtG")]
    [InlineData("\U00030001", "", "SimSun-ExtG")]
    [InlineData("\u0A05", "", "Nirmala UI")]
    // None of the fonts for this script is installed.
    [InlineData("\uA000", "", "Lucida Sans Unicode")]
    public void ScriptChoosesFont(string text, string language, string expected)
    {
        Assert.Equal(expected, FindFirst(new FallbackRequest(char.ConvertToUtf32(text, 0), Regular, language)));
    }

    [Theory]
    [InlineData("\u0628", true, "Courier New")]
    [InlineData("\u05D0", true, "Courier New")]
    [InlineData("\u05D0", false, "Segoe UI")]
    [InlineData("\u0915", true, "Nirmala UI")]
    public void SomeScriptsHaveMonospaceFont(string text, bool isMonospace, string expected)
    {
        Assert.Equal(expected, FindFirst(new FallbackRequest(text[0], Regular, "", isMonospace: isMonospace)));
    }

    [Fact]
    public void PictureHasFontWithColors()
    {
        Assert.Equal("Segoe UI Emoji", FindFirst(new FallbackRequest(0x1F46A, Regular, "", isEmoji: true)));
    }

    // The language of the system only matters if that of the text does not decide.
    [Theory]
    [InlineData("ja-JP", "", "Yu Gothic")]
    [InlineData("ja-JP", "en", "Yu Gothic")]
    [InlineData("ja-JP", "zh", "Microsoft YaHei")]
    [InlineData("zh-TW", "", "Microsoft JhengHei")]
    public void SystemDecidesAboutIdeographs(string systemLanguage, string language, string expected)
    {
        Assert.Equal(expected, FindFirst(new FallbackRequest(0x6F22, Regular, language), systemLanguage));
    }

    // The language for the search of DirectWrite. That of the text is only useful for ideographs if it has them.
    [Theory]
    [InlineData("\u6F22", "", "en-US", "zh-Hans")]
    [InlineData("\u6F22", "de", "ja-JP", "ja-JP")]
    [InlineData("\u6F22", "ko", "ja-JP", "ko")]
    [InlineData("\u0628", "", "en-US", "en-US")]
    [InlineData("\u0628", "fa", "ja-JP", "fa")]
    public void SearchHasLanguage(string text, string language, string systemLanguage, string expected)
    {
        var fonts = new WindowsFallbackFonts(static _ => false, systemLanguage);
        Assert.Equal(expected, fonts.FindLanguage(new FallbackRequest(text[0], Regular, language)));
    }

    // If the first font lacks the character, those with many scripts follow. Ideographs have a list of their own.
    [Theory]
    [InlineData("\u0915", "Tahoma")]
    [InlineData("\u6F22", "Arial Unicode MS")]
    public void FontsWithManyScriptsFollow(string text, string expected)
    {
        var fonts = new WindowsFallbackFonts(static name => Installed.Contains(name), "en-US");
        Assert.Equal(expected, fonts.FindFamilies(new FallbackRequest(text[0], Regular, ""))[1]);
    }

    private static string FindFirst(FallbackRequest request, string systemLanguage = "en-US")
    {
        var fonts = new WindowsFallbackFonts(static name => Installed.Contains(name, StringComparer.OrdinalIgnoreCase), systemLanguage);
        return fonts.FindFamilies(request)[0];
    }
}
