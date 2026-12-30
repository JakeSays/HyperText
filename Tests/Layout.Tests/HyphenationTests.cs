using System.Text;
using HyperText.Layout.Hyphenation;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class HyphenationTests
{
    [Theory]
    [InlineData("en", "hyphenation", "hy-phen-a-tion")]
    [InlineData("en-US", "representative", "rep-re-sen-ta-tive")]
    [InlineData("en-GB", "representative", "rep-res-ent-at-ive")]
    [InlineData("de", "Silbentrennung", "Sil-ben-tren-nung")]
    [InlineData("de-AT", "Donaudampfschifffahrt", "Do-nau-dampf-schiff-fahrt")]
    [InlineData("fr", "anticonstitutionnellement", "an-ti-cons-ti-tu-tion-nel-le-ment")]
    [InlineData("es-MX", "responsabilidad", "res-pon-sa-bi-li-dad")]
    // A word with another letter than those of the language only breaks at soft hyphens
    [InlineData("en", "hy\u00ADphen\u0436ation", "hy\u00AD-phen\u0436ation")]
    [InlineData("en", "a", "a")]
    public void PatternsFindSyllables(string language, string word, string expected)
    {
        var breaks = new bool[word.Length];
        HyphenationLanguages.Find(language)!.FindBreaks(word, breaks);
        var result = new StringBuilder();
        for (var i = 0; i < word.Length; i++)
        {
            if (breaks[i])
            {
                result.Append('-');
            }

            result.Append(word[i]);
        }

        Assert.Equal(expected, result.ToString());
    }

    [Theory]
    [InlineData("en", "en-us")]
    [InlineData("EN-us", "en-us")]
    [InlineData("en-AU", "en-gb")]
    [InlineData("en-PR", "en-us")]
    [InlineData("de-DE", "de-1996")]
    [InlineData("de-CH-1901", "de-ch-1901")]
    [InlineData("no", "nb")]
    [InlineData("am-ET", "und-ethi")]
    [InlineData("ja", null)]
    [InlineData("", null)]
    public void LanguageSelectsPatterns(string language, string? expected)
    {
        Assert.Equal(expected, HyphenationLanguages.Find(language)?.Language);
    }

    // Each place is the number of characters before the break, from the end to the start.
    [Theory]
    [InlineData("hyphens: auto", "hyphenation", new[] { 7, 6, 2 })]
    [InlineData("hyphens: auto", " \"hyphenation\",", new[] { 9, 8, 4 })]
    [InlineData("hyphens: auto; hyphenate-limit-chars: 12", "hyphenation", new int[0])]
    [InlineData("hyphens: auto; hyphenate-limit-chars: auto 3", "hyphenation", new[] { 7, 6 })]
    [InlineData("hyphens: auto; hyphenate-limit-chars: auto 2 6", "hyphenation", new[] { 2 })]
    // An English word with a capital letter at the start does not break
    [InlineData("hyphens: auto", "Hyphenation", new int[0])]
    public void LimitsApplyToWord(string style, string text, int[] expected)
    {
        using var page = new UpdatedPage($"<div id=x lang=en style=\"{style}\">a</div>");
        var hyphenator = Hyphenator.Create(page.GetBox("x").Style);
        Assert.Equal(expected, hyphenator!.FindAll(text));
    }

    [Theory]
    [InlineData("en", "hyphens: manual")]
    [InlineData("en", "hyphens: none")]
    [InlineData("ja", "hyphens: auto")]
    [InlineData("", "hyphens: auto")]
    public void OtherTextDoesNotBreak(string language, string style)
    {
        using var page = new UpdatedPage($"<div id=x lang=\"{language}\" style=\"{style}\">a</div>");
        Assert.Null(Hyphenator.Create(page.GetBox("x").Style));
    }

    [Fact]
    public void HyphenatedLinesAreLikeInChrome()
    {
        ElementPlaces.CheckFile("Hyphens.txt", includesTexts: true);
    }
}
