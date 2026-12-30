using System.Linq;
using HyperText.Painting.Fonts;
using HyperText.Style;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

// The scripts of characters, which decide about the font for characters that the fonts of a style lack
public sealed class LikelyScriptTests
{
    [Theory]
    [InlineData('a', "Latn", true)]
    [InlineData('\u304B', "Hira", true)]
    // Marks that belong to several scripts, in the block of a single one
    [InlineData('\u060C', "Arab", false)]
    [InlineData('\u0964', "Deva", false)]
    [InlineData('\u3002', "Hani", false)]
    [InlineData('\u30FC', "Kana", false)]
    // Signs of all scripts
    [InlineData('\u2460', null, false)]
    [InlineData('!', null, false)]
    public void BlockTellsScript(char character, string? script, bool isLetter)
    {
        Assert.Equal(script, LikelyScripts.Find(character));
        Assert.Equal(isLetter, LikelyScripts.IsLetter(character));
    }

    // The font for the ideograph also displays the sign before it, unless it lacks this sign.
    [Theory]
    [InlineData('\u2460')]
    [InlineData('\u3002')]
    public void LettersChooseFont(char sign)
    {
        const string Ideograph = "\u6F22";
        var typeface = Assert.Single(FindFonts(Ideograph));
        var expectedCount = typeface.ContainsGlyph(sign)
            ? 1
            : 2;
        var fonts = FindFonts(sign + Ideograph);
        Assert.Equal(expectedCount, fonts.Length);
        Assert.Contains(typeface.FamilyName, fonts.Select(static font => font.FamilyName));
    }

    private static SKTypeface[] FindFonts(string text)
    {
        var shapedText = new SkiaFontProvider().Shape(text, 0, text.Length, ComputedStyle.Initial, false);
        return shapedText.Parts.Select(static part => Assert.IsType<SizedFont>(part.Run.Font).Face.Typeface).DistinctBy(static font => font.FamilyName).ToArray();
    }
}
