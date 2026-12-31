using System.Linq;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

// Korean text with a font of 20 pixels, whose feature "calt" makes the spaces between Korean words
// wider.
public sealed class KoreanTextTests
{
    private const string StyleSheet = "<style>@font-face { font-family: web; src: url(korean.otf) } p { font-family: web }</style>";

    // Four syllables, and the space if the feature is off or on
    private const string Words = "\uD55C\uAD6D\uC5B4 \uB2E8";
    private const float SyllableLength = 73.6f;
    private const float UsualSpace = 4.48f;
    private const float KoreanSpace = 5.6f;

    [Theory]
    [InlineData("", KoreanSpace)]
    [InlineData("lang=ko", KoreanSpace)]
    [InlineData("lang=ja", KoreanSpace)]
    [InlineData("lang=de-x-private", KoreanSpace)]
    [InlineData("style=\"font-language-override: 'KOR '\"", KoreanSpace)]
    [InlineData("style=\"font-feature-settings: 'calt' 0\"", UsualSpace)]
    [InlineData("style='font-variant-ligatures: no-contextual'", UsualSpace)]
    public void FontAdjustsSpaces(string attributes, float expected)
    {
        const float Tolerance = 0.05f;
        using var page = new WebFontPage($"{StyleSheet}<p {attributes}>{Words}</p>");
        page.AddAll();
        Assert.Equal(SyllableLength + expected, page.FindTexts().Sum(static item => item.Rect.Size.Width.ToSingle()), Tolerance);
    }
}
