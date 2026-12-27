using System;
using SkiaSharp;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Style;

namespace Std.Html.Painting.Fonts;

// The weight, the width and the slant that a style asks for. Together with a family, they select a font.
internal readonly struct FontTraits : IEquatable<FontTraits>
{
    // The slant of an italic font in degrees
    private const double ItalicAngle = 14;

    public int Weight { get; }

    public SKFontStyleWidth Width { get; }

    public bool IsItalic { get; }

    public SKFontStyle SkiaStyle => new(Weight, (int)Width, IsItalic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);

    public FontTraits(int weight, SKFontStyleWidth width, bool isItalic)
    {
        Weight = weight;
        Width = width;
        IsItalic = isItalic;
    }

    public static FontTraits Create(FontStyleGroup font)
    {
        return new FontTraits((int)font.FontWeight, FindWidth(font.FontStretch), IsSlanted(font.FontStyle));
    }

    public bool Equals(FontTraits other)
    {
        return Weight == other.Weight && Width == other.Width && IsItalic == other.IsItalic;
    }

    public override bool Equals(object? obj)
    {
        return obj is FontTraits other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Weight, Width, IsItalic);
    }

    // The width of a font file for the factor of a style. Chromium treats all narrow fonts alike.
    private static SKFontStyleWidth FindWidth(float factor)
    {
        return factor switch
        {
            <= 0.875f => SKFontStyleWidth.SemiCondensed,
            < 1.125f => SKFontStyleWidth.Normal,
            < 1.25f => SKFontStyleWidth.SemiExpanded,
            < 1.5f => SKFontStyleWidth.Expanded,
            < 2 => SKFontStyleWidth.ExtraExpanded,
            _ => SKFontStyleWidth.UltraExpanded,
        };
    }

    private static bool IsSlanted(CssValue style)
    {
        return style switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Italic or CssValueKeyword.Oblique } => true,
            CssListValue { Values: [_, CssNumericValue angle] } => angle.Number == ItalicAngle,
            _ => false,
        };
    }
}
