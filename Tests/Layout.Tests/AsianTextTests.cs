using System.Text;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using Xunit;

namespace HyperText.Layout.Tests;

// The classes of languages and characters for Chinese, Japanese and Korean text
public sealed class AsianTextTests
{
    [Theory]
    [InlineData("ja", nameof(AsianLanguage.Japanese))]
    [InlineData("JA-jp", nameof(AsianLanguage.Japanese))]
    [InlineData("en-Jpan", nameof(AsianLanguage.Japanese))]
    [InlineData("ko-KR", nameof(AsianLanguage.Korean))]
    [InlineData("zh", nameof(AsianLanguage.SimplifiedChinese))]
    [InlineData("zh-CN", nameof(AsianLanguage.SimplifiedChinese))]
    [InlineData("zh_TW", nameof(AsianLanguage.TraditionalChinese))]
    [InlineData("zh-HK", nameof(AsianLanguage.TraditionalChinese))]
    // The script counts more than the language
    [InlineData("zh-Hant", nameof(AsianLanguage.TraditionalChinese))]
    [InlineData("zh-Hant-CN", nameof(AsianLanguage.TraditionalChinese))]
    [InlineData("zh-Hans-TW", nameof(AsianLanguage.SimplifiedChinese))]
    [InlineData("zh-Latn", nameof(AsianLanguage.None))]
    [InlineData("zh-Latn-TW", nameof(AsianLanguage.None))]
    [InlineData("zh-Wxyz", nameof(AsianLanguage.SimplifiedChinese))]
    [InlineData("yue", nameof(AsianLanguage.TraditionalChinese))]
    [InlineData("cmn-CN", nameof(AsianLanguage.SimplifiedChinese))]
    [InlineData("en-US", nameof(AsianLanguage.None))]
    [InlineData("", nameof(AsianLanguage.None))]
    public void NameSelectsLanguage(string name, string expected)
    {
        Assert.Equal(expected, AsianLanguages.Find(name).ToString());
    }

    [Theory]
    [InlineData('\u300C', nameof(PunctuationKind.Open))]
    [InlineData('\uFF08', nameof(PunctuationKind.Open))]
    [InlineData('\u300D', nameof(PunctuationKind.Close))]
    [InlineData('(', nameof(PunctuationKind.NarrowOpen))]
    [InlineData(')', nameof(PunctuationKind.NarrowClose))]
    [InlineData('\u3002', nameof(PunctuationKind.Dot))]
    [InlineData('\u30FB', nameof(PunctuationKind.Middle))]
    [InlineData('\u3000', nameof(PunctuationKind.Middle))]
    [InlineData('\uFF1A', nameof(PunctuationKind.Colon))]
    [InlineData('\uFF1B', nameof(PunctuationKind.Semicolon))]
    [InlineData('\u201C', nameof(PunctuationKind.OpenQuote))]
    [InlineData('\u2019', nameof(PunctuationKind.CloseQuote))]
    [InlineData('a', nameof(PunctuationKind.Other))]
    [InlineData('\u6C34', nameof(PunctuationKind.Other))]
    public void CharacterHasPunctuationKind(char character, string expected)
    {
        Assert.Equal(expected, AsianPunctuation.GetKind(character).ToString());
    }

    // An opening mark loses its empty half after another mark, and a closing one before another
    // mark.
    [Fact]
    public void NeighborsMakePunctuationNarrow()
    {
        Assert.True(AsianPunctuation.IsNarrowAfter(PunctuationKind.Open, PunctuationKind.Open));
        Assert.True(AsianPunctuation.IsNarrowAfter(PunctuationKind.Open, PunctuationKind.Close));
        Assert.False(AsianPunctuation.IsNarrowAfter(PunctuationKind.Open, PunctuationKind.Other));
        Assert.False(AsianPunctuation.IsNarrowAfter(PunctuationKind.Close, PunctuationKind.Open));
        Assert.True(AsianPunctuation.IsNarrowBefore(PunctuationKind.Close, PunctuationKind.Close));
        Assert.True(AsianPunctuation.IsNarrowBefore(PunctuationKind.Close, PunctuationKind.NarrowClose));
        Assert.False(AsianPunctuation.IsNarrowBefore(PunctuationKind.Close, PunctuationKind.Open));
        Assert.False(AsianPunctuation.IsNarrowBefore(PunctuationKind.Other, PunctuationKind.Close));
    }

    [Theory]
    [InlineData("\u6C34", nameof(SpacingKind.Wide))]
    [InlineData("\u3042", nameof(SpacingKind.Wide))]
    [InlineData("\U00020000", nameof(SpacingKind.Wide))]
    [InlineData("a", nameof(SpacingKind.Narrow))]
    [InlineData("1", nameof(SpacingKind.Narrow))]
    [InlineData("\u0430", nameof(SpacingKind.Narrow))]
    [InlineData("%", nameof(SpacingKind.Conditional))]
    [InlineData("\"", nameof(SpacingKind.Other))]
    [InlineData(" ", nameof(SpacingKind.Other))]
    [InlineData("+", nameof(SpacingKind.Other))]
    public void CharacterHasSpacingKind(string character, string expected)
    {
        Assert.Equal(expected, SpacingKinds.Find(Rune.GetRuneAt(character, 0)).ToString());
    }

    [Theory]
    [InlineData("none", "horizontal-tb", null)]
    [InlineData("filled", "horizontal-tb", "\u2022")]
    [InlineData("open", "horizontal-tb", "\u25E6")]
    // The usual mark in vertical lines is another one, but not if the whole line is turned
    [InlineData("filled", "vertical-rl", "\uFE45")]
    [InlineData("filled", "sideways-rl", "\u2022")]
    [InlineData("open sesame", "horizontal-tb", "\uFE46")]
    [InlineData("double-circle", "horizontal-tb", "\u25C9")]
    [InlineData("triangle open", "horizontal-tb", "\u25B3")]
    [InlineData("'x'", "horizontal-tb", "x")]
    public void StyleSelectsEmphasisMark(string mark, string writingMode, string? expected)
    {
        using var page = new UpdatedPage($"<div id=x style=\"text-emphasis-style: {mark}; writing-mode: {writingMode}\">a</div>");
        Assert.Equal(expected, page.GetBox("x").Style.EmphasisSign);
    }

    [Theory]
    [InlineData("over right", "horizontal-tb", false)]
    [InlineData("under right", "horizontal-tb", true)]
    [InlineData("under right", "vertical-rl", false)]
    [InlineData("over left", "vertical-rl", true)]
    [InlineData("over left", "sideways-lr", false)]
    [InlineData("over right", "sideways-lr", true)]
    public void PositionSelectsSide(string position, string writingMode, bool isBelow)
    {
        using var page = new UpdatedPage($"<div id=x style=\"text-emphasis-position: {position}; writing-mode: {writingMode}\">a</div>");
        Assert.Equal(isBelow, page.GetBox("x").Style.HasEmphasisBelow);
    }
}
