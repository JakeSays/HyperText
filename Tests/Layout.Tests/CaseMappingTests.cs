using System.Text;
using HyperText.Layout.Text;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class CaseMappingTests
{
    [Theory]
    [InlineData("stra\u00DFe", "", "STRASSE")]
    [InlineData("\uFB01ne", "", "FINE")]
    [InlineData("i\u0131\u017F", "", "IIS")]
    [InlineData("i\u0131", "tr", "\u0130I")]
    // Greek capital letters lose their accents
    [InlineData("\u03AC\u03BD\u03B8\u03C1\u03C9\u03C0\u03BF\u03C2", "el", "\u0391\u039D\u0398\u03A1\u03A9\u03A0\u039F\u03A3")]
    [InlineData("\u03AC", "", "\u0386")]
    // The dot of a Lithuanian "i" below an accent disappears
    [InlineData("i\u0307\u0300", "lt", "I\u0300")]
    [InlineData("i\u0307\u0300", "", "I\u0307\u0300")]
    [InlineData("a\u0307", "lt", "A\u0307")]
    public void TextBecomesUpperCase(string text, string language, string expected)
    {
        Assert.Equal(expected, CaseMapping.ToUpper(text, language));
    }

    [Theory]
    [InlineData("STRASSE", "", "strasse")]
    [InlineData("I\u0130\u212A", "", "ii\u0307k")]
    [InlineData("I\u0130", "tr", "\u0131i")]
    [InlineData("I\u0307 I\u0323\u0307 I\u0301\u0307 A\u0307", "az", "i i\u0323 \u0131\u0301\u0307 a\u0307")]
    [InlineData("\u00CC\u00CD\u0128", "lt", "i\u0307\u0300i\u0307\u0301i\u0307\u0303")]
    [InlineData("I\u0300 J\u0323\u0301 \u012E\u0303 I J\u0323", "lt", "i\u0307\u0300 j\u0307\u0323\u0301 \u012F\u0307\u0303 i j\u0323")]
    [InlineData("\u039F\u0394\u039F\u03A3 \u03A3", "", "\u03BF\u03B4\u03BF\u03C2 \u03C3")]
    public void TextBecomesLowerCase(string text, string language, string expected)
    {
        Assert.Equal(expected, CaseMapping.ToLower(text, language));
    }

    [Theory]
    [InlineData('a', true)]
    [InlineData('\u00DF', true)]
    [InlineData('\u0131', true)]
    [InlineData('A', false)]
    [InlineData('1', false)]
    [InlineData('\u6C34', false)]
    public void SomeCharactersHaveCapitalForm(char character, bool expected)
    {
        Assert.Equal(expected, CaseMapping.ChangesInUpperCase(new Rune(character)));
    }
}
