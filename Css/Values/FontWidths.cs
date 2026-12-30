using System;
using System.Collections.Immutable;

namespace HyperText.Css.Values;

// The keywords for the width of letters, such as "condensed", and their factors
internal static class FontWidths
{
    private static readonly ImmutableArray<(CssValueKeyword Keyword, float Width)> Widths =
    [
        (CssValueKeyword.UltraCondensed, 0.5f),
        (CssValueKeyword.ExtraCondensed, 0.625f),
        (CssValueKeyword.Condensed, 0.75f),
        (CssValueKeyword.SemiCondensed, 0.875f),
        (CssValueKeyword.Normal, 1),
        (CssValueKeyword.SemiExpanded, 1.125f),
        (CssValueKeyword.Expanded, 1.25f),
        (CssValueKeyword.ExtraExpanded, 1.5f),
        (CssValueKeyword.UltraExpanded, 2),
    ];

    public static float GetWidth(CssValueKeyword keyword)
    {
        foreach (var entry in Widths)
        {
            if (entry.Keyword == keyword)
            {
                return entry.Width;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The keyword is not a width.");
    }

    // The result is null for a width between two keywords.
    public static CssValueKeyword? FindKeyword(float width)
    {
        foreach (var entry in Widths)
        {
            if (entry.Width == width)
            {
                return entry.Keyword;
            }
        }

        return null;
    }
}
