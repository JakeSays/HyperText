using System.Linq;
using System.Text;
using HyperText.Layout.Decorations;
using HyperText.Layout.Text;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

// Japanese text with a font of 20 pixels, in which each ideograph is a square
public sealed class AsianFontTests
{
    private const string StyleSheet = "<style>@font-face { font-family: web; src: url(japanese.otf) } p { font-family: web }</style>";

    // A mark only uses half of its square beside another one.
    [Theory]
    [InlineData("", "\u56FD\uFF08\u56FD\uFF09\u56FD", 100)]
    [InlineData("", "\u56FD\uFF09\uFF08\u56FD", 70)]
    [InlineData("", "\u56FD\uFF09\uFF09\u56FD", 70)]
    [InlineData("", "\u56FD\uFF08\uFF08\u56FD", 70)]
    [InlineData("", "\u56FD\u3002\uFF09\u56FD", 70)]
    [InlineData("text-spacing-trim: space-all", "\u56FD\uFF09\uFF08\u56FD", 80)]
    // The same happens between two elements
    [InlineData("", "\u56FD\uFF09<b style='font-weight: normal'>\uFF08\u56FD</b>", 70)]
    // In two lines, both marks keep their whole square
    [InlineData("", "\u56FD\uFF09<br>\uFF08\u56FD", 80)]
    public void PunctuationIsNarrowBesideOther(string style, string content, float expected)
    {
        Assert.Equal(expected, FindLength($"<p style='{style}'>{content}</p>", false), 0.1f);
        Assert.Equal(expected, FindLength($"<p style='writing-mode: vertical-rl; height: 200px; {style}'>{content}</p>", true), 0.1f);
    }

    // The space between an ideograph and a Latin letter is an eighth of the font size.
    [Theory]
    [InlineData("\u56FDa", 2.5f)]
    [InlineData("a\u56FDa", 5)]
    [InlineData("\u56FD1", 2.5f)]
    [InlineData("\u56FD a", 0)]
    [InlineData("\u56FD\u6C34", 0)]
    [InlineData("\u56FD+", 0)]
    public void IdeographsHaveSpaceBesideLetters(string text, float expected)
    {
        var normal = FindLength($"<p style='text-autospace: no-autospace'>{text}</p>", false);
        var spaced = FindLength($"<p style='text-autospace: normal'>{text}</p>", false);
        Assert.Equal(expected, spaced - normal, 0.1f);
    }

    // The two characters are always separate parts, because they belong to different scripts.
    [Theory]
    [InlineData("mixed", "Upright Turned")]
    [InlineData("upright", "Upright Upright")]
    [InlineData("sideways", "Turned Turned")]
    public void OrientationSelectsPose(string orientation, string expected)
    {
        using var page = CreatePage($"<p style='writing-mode: vertical-rl; text-orientation: {orientation}'>\u56FDa</p>");
        Assert.Equal(expected, string.Join(' ', page.FindBlocks().Select(static block => block.Pose)));
    }

    // Each mark has half the size of the text, and spaces and punctuation marks do not get one.
    [Theory]
    [InlineData("\u56FD\u6C34", 2)]
    [InlineData("\u56FD\u3001 a", 2)]
    [InlineData("a, b", 2)]
    [InlineData("\u3001", 0)]
    public void CharactersHaveEmphasisMarks(string text, int expected)
    {
        const float MarkSize = 10;
        using var page = CreatePage($"<p style='text-emphasis: dot'>{text}</p>");
        var marks = page.FindBlocks().Where(static block => block.Font.Size is MarkSize);
        Assert.Equal(expected, marks.Sum(static block => block.Glyphs.Length));
    }

    [Theory]
    [InlineData("a", true)]
    [InlineData("\u56FD", true)]
    [InlineData("%", true)]
    [InlineData("\uFF20", true)]
    [InlineData("\U0001F600", true)]
    [InlineData(" ", false)]
    [InlineData("\u3000", false)]
    [InlineData("-", false)]
    [InlineData("\u300C", false)]
    [InlineData("\u200B", false)]
    public void MostCharactersCanHaveMark(string character, bool expected)
    {
        Assert.Equal(expected, EmphasisPlacer.CanHaveMark(Rune.GetRuneAt(character, 0)));
    }

    // The kind of a mark depends on the font. In Japanese ones, full stops are in a corner and
    // colons in the middle.
    [Fact]
    public void FontKnowsPlacesOfPunctuation()
    {
        using var page = CreatePage("<p>\u56FD</p>");
        var style = page.FindTexts()[0].Style;
        var fonts = page.Render().Tree.Fonts;
        Assert.Equal(PunctuationKind.Close, fonts.GetPunctuationKind(style, '\u3002'));
        Assert.Equal(PunctuationKind.Middle, fonts.GetPunctuationKind(style, '\uFF1A'));
        Assert.Equal(PunctuationKind.Open, fonts.GetPunctuationKind(style, '\uFF08'));
    }

    private static WebFontPage CreatePage(string markup)
    {
        var page = new WebFontPage(StyleSheet + markup);
        page.AddAll();
        return page;
    }

    // The length of all texts together, which are in one line.
    private static float FindLength(string markup, bool isVertical)
    {
        using var page = CreatePage(markup);
        var texts = page.FindTexts();
        Assert.NotEmpty(texts);
        return texts.Sum(item => isVertical
            ? item.Rect.Size.Height.ToSingle()
            : item.Rect.Size.Width.ToSingle());
    }
}
