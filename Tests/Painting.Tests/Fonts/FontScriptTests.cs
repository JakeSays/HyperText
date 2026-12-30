using System.Linq;
using HarfBuzzSharp;
using HyperText.Css;
using HyperText.Painting.Fonts;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

// The scripts of languages and characters
public sealed class FontScriptTests
{
    [Theory]
    [InlineData("ja", nameof(FontScript.Japanese))]
    [InlineData("ko-KR", nameof(FontScript.Korean))]
    [InlineData("zh-CN", nameof(FontScript.SimplifiedChinese))]
    [InlineData("zh-TW", nameof(FontScript.TraditionalChinese))]
    [InlineData("ar-EG", nameof(FontScript.Arabic))]
    [InlineData("ur", nameof(FontScript.Nastaliq))]
    [InlineData("ru", nameof(FontScript.Cyrillic))]
    [InlineData("hi", nameof(FontScript.Devanagari))]
    [InlineData("el", nameof(FontScript.Greek))]
    // The script counts more than the language, but a country never does
    [InlineData("en-Cyrl", nameof(FontScript.Cyrillic))]
    [InlineData("ar-Latn", nameof(FontScript.Common))]
    [InlineData("zh-yue-Latn", nameof(FontScript.Common))]
    [InlineData("en-AR", nameof(FontScript.Common))]
    [InlineData("en", nameof(FontScript.Common))]
    [InlineData("", nameof(FontScript.Common))]
    public void LanguageHasScript(string language, string expected)
    {
        Assert.Equal(expected, FontScripts.Find(language).ToString());
    }

    [Fact]
    public void CommonScriptHasAllGeneralFonts()
    {
        CssValueKeyword[] names = [CssValueKeyword.Serif, CssValueKeyword.SansSerif, CssValueKeyword.Monospace];
        foreach (var name in names)
        {
            Assert.NotEmpty(DefaultFonts.Find(FontScript.Common, name));
        }
    }

    // A script that lacks fonts of its own uses those for all scripts, but the caller has to look for them.
    [Fact]
    public void NastaliqFallsBackToArabic()
    {
        var name = CssValueKeyword.Monospace;
        Assert.Equal(DefaultFonts.Find(FontScript.Arabic, name), DefaultFonts.Find(FontScript.Nastaliq, name));
    }

    [Fact]
    public void MarkKnowsItsScripts()
    {
        // The Arabic sign for a double vowel, the Japanese sign for a long vowel, and a letter
        Assert.Equal(Script.Inherited, ScriptExtensions.Instance.Find(0x64B)[0]);
        Assert.Contains(Script.Arabic, ScriptExtensions.Instance.Find(0x64B));
        Assert.Contains(Script.Hiragana, ScriptExtensions.Instance.Find(0x30FC));
        Assert.Empty(ScriptExtensions.Instance.Find('a'));
    }

    [Theory]
    [InlineData("abc", "abc-")]
    [InlineData("\u6C34\u3042", "\u6C34\u3042+")]
    [InlineData("a\u6C34b", "a-|\u6C34+|b-")]
    // An accent stays with its letter
    [InlineData("\u3042\u3099a", "\u3042\u3099+|a-")]
    [InlineData("a\u0301\u6C34", "a\u0301-|\u6C34+")]
    [InlineData("a\U0001F600", "a-|\U0001F600+")]
    public void VerticalTextIsSplitBetweenPoses(string text, string expected)
    {
        var parts = UprightCharacters.Split(text, new TextRun(0, text.Length, Script.Common, false, false))
            .Select(Describe);
        Assert.Equal(expected, string.Join('|', parts));

        string Describe(TextRun run)
        {
            var letters = text[run.Start..run.End];
            return run.IsUpright
                ? letters + "+"
                : letters + "-";
        }
    }
}
