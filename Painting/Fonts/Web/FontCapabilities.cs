using System;
using HyperText.Css;
using HyperText.Css.Rules;
using HyperText.Css.Values;

namespace HyperText.Painting.Fonts.Web;

// The styles that a font of a style sheet is for
internal readonly struct FontCapabilities : IEquatable<FontCapabilities>
{
    private const float NormalWeight = 400;
    private const float NormalWidth = 100;

    // A font that is for all styles that its file contains
    public static readonly FontCapabilities Automatic = new(new FontRange(NormalWeight, true), new FontRange(NormalWidth, true), new FontRange(0, true));

    public FontRange Weight { get; }

    // The width in percent of the normal one
    public FontRange Width { get; }

    // The slant in degrees
    public FontRange Slant { get; }

    public FontCapabilities(FontRange weight, FontRange width, FontRange slant)
    {
        Weight = weight;
        Width = width;
        Slant = slant;
    }

    public static FontCapabilities Create(CssDescriptorRule rule)
    {
        return new FontCapabilities(
            FindWeight(rule.Find(CssDescriptor.FontWeight)),
            FindWidth(rule.Find(CssDescriptor.FontStretch)),
            FindSlant(rule.Find(CssDescriptor.FontStyle)));
    }

    // The smallest capabilities that include both
    public FontCapabilities Unite(FontCapabilities other)
    {
        return new FontCapabilities(Weight.Unite(other.Weight), Width.Unite(other.Width), Slant.Unite(other.Slant));
    }

    public bool Equals(FontCapabilities other)
    {
        return Weight.Equals(other.Weight) && Width.Equals(other.Width) && Slant.Equals(other.Slant);
    }

    public override bool Equals(object? obj)
    {
        return obj is FontCapabilities other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Weight, Width, Slant);
    }

    private static FontRange FindWeight(CssValue? value)
    {
        const float BoldWeight = 700;
        return value switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Normal } => new FontRange(NormalWeight, false),
            CssKeywordValue { Keyword: CssValueKeyword.Bold } => new FontRange(BoldWeight, false),
            _ => FindRange(value, 0) ?? new FontRange(NormalWeight, true),
        };
    }

    private static FontRange FindWidth(CssValue? value)
    {
        return value switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Normal } => new FontRange(NormalWidth, false),
            CssKeywordValue { Keyword: CssValueKeyword.UltraCondensed } => new FontRange(50, false),
            CssKeywordValue { Keyword: CssValueKeyword.ExtraCondensed } => new FontRange(62.5f, false),
            CssKeywordValue { Keyword: CssValueKeyword.Condensed } => new FontRange(75, false),
            CssKeywordValue { Keyword: CssValueKeyword.SemiCondensed } => new FontRange(87.5f, false),
            CssKeywordValue { Keyword: CssValueKeyword.SemiExpanded } => new FontRange(112.5f, false),
            CssKeywordValue { Keyword: CssValueKeyword.Expanded } => new FontRange(125, false),
            CssKeywordValue { Keyword: CssValueKeyword.ExtraExpanded } => new FontRange(150, false),
            CssKeywordValue { Keyword: CssValueKeyword.UltraExpanded } => new FontRange(200, false),
            _ => FindRange(value, 0) ?? new FontRange(NormalWidth, true),
        };
    }

    // The angles come after the word "oblique".
    private static FontRange FindSlant(CssValue? value)
    {
        return value switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Normal } => new FontRange(0, false),
            CssKeywordValue { Keyword: CssValueKeyword.Italic or CssValueKeyword.Oblique } => new FontRange(FontRequest.ItalicSlant, false),
            CssListValue => FindRange(value, 1) ?? new FontRange(0, true),
            _ => new FontRange(0, true),
        };
    }

    // The result is null if the value does not contain a known number at the index.
    private static FontRange? FindRange(CssValue? value, int index)
    {
        if (value is not CssListValue list)
        {
            return FontNumbers.Find(value) is { } single
                ? new FontRange(single, false)
                : null;
        }

        return list.Values.Length > index
            && FontNumbers.Find(list.Values[index]) is { } first
            && FontNumbers.Find(list.Values[^1]) is { } last
            ? new FontRange(first, last)
            : null;
    }
}
