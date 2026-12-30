using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Painting.Fonts.Web;

// The weight, the width and the slant in a style. In contrast to installed fonts, all numbers are possible.
internal readonly struct FontRequest
{
    // The slant of an italic font in degrees
    public const float ItalicSlant = 14;

    private const float FullPercentage = 100;

    public float Weight { get; }

    // The width in percent of the normal one
    public float Width { get; }

    // The slant in degrees
    public float Slant { get; }

    // Whether the style contains the word "italic". Some fonts have different letters for this.
    public bool IsItalic { get; }

    public FontRequest(float weight, float width, float slant, bool isItalic)
    {
        Weight = weight;
        Width = width;
        Slant = slant;
        IsItalic = isItalic;
    }

    public static FontRequest Create(FontStyleGroup font)
    {
        var isItalic = font.FontStyle is CssKeywordValue { Keyword: CssValueKeyword.Italic };
        var slant = font.FontStyle switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Italic or CssValueKeyword.Oblique } => ItalicSlant,
            CssListValue { Values: [_, var angle] } => FontNumbers.Find(angle) ?? 0,
            _ => 0,
        };
        return new FontRequest(font.FontWeight, font.FontStretch * FullPercentage, slant, isItalic);
    }
}
