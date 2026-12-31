using System.Linq;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

// The property "font-variant-caps" with a font of 20 pixels that lacks the glyphs for it. Letters
// of 14 pixels then replace them.
public sealed class SmallCapitalTests
{
    private const string StyleSheet = "<style>@font-face { font-family: web; src: url(japanese.otf) } p { font-family: web }</style>";

    // Each part of the text appears with the size of its font and the number of its glyphs.
    [Theory]
    [InlineData("normal", "aA1", "20:3")]
    [InlineData("small-caps", "aA1", "14:1 20:2")]
    [InlineData("all-small-caps", "aA1", "14:1 14:2")]
    [InlineData("petite-caps", "aA1", "14:1 20:2")]
    [InlineData("all-petite-caps", "aA1", "14:1 14:2")]
    [InlineData("unicase", "aA1", "20:1 14:2")]
    [InlineData("titling-caps", "aA1", "20:3")]
    [InlineData("small-caps; font-synthesis: none", "aA1", "20:3")]
    // The capital of the German sharp "s" consists of two letters, and that of the ligature of
    // three
    [InlineData("small-caps", "\u00DF", "14:2")]
    [InlineData("small-caps", "a\u00DFa1", "14:4 20:1")]
    [InlineData("small-caps", "\uFB03", "14:3")]
    public void SizeDependsOnValue(string value, string text, string expected)
    {
        using var page = new WebFontPage($"{StyleSheet}<p style='font-variant-caps: {value}'>{text}</p>");
        page.AddAll();
        Assert.Equal(expected, string.Join(' ', page.FindBlocks().Select(static block => $"{block.Font.Size}:{block.Glyphs.Length}")));
    }

    // Small capitals look like capital letters.
    [Fact]
    public void LettersAreCapital()
    {
        using var page = new WebFontPage($"{StyleSheet}<p style='font-variant-caps: small-caps'>aA</p>");
        page.AddAll();
        var blocks = page.FindBlocks();
        Assert.Equal(blocks[1].Glyphs, blocks[0].Glyphs);
    }
}
