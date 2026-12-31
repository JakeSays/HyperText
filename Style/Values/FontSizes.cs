using System;
using HyperText.Css;

namespace HyperText.Style.Values;

// The sizes for words such as "small" and "x-large". They depend on the size that the user chose
// for "medium".
internal static class FontSizes
{
    public const int MediumIndex = 3;

    private const int SizeCount = 8;

    // The factor for "larger" and "smaller"
    private const double RelativeFactor = 1.2;

    // The tables cover these sizes of "medium". All browsers have about the same tables since the
    // 1990s.
    private const int MinimumMedium = 9;
    private const int MaximumMedium = 16;

    // For other sizes of "medium"
    private static ReadOnlySpan<float> Factors => [0.6f, 0.75f, 0.89f, 1, 1.2f, 1.5f, 2, 3];

    private static ReadOnlySpan<byte> StandardSizes =>
    [
        9, 9, 9, 9, 11, 14, 18, 27,
        9, 9, 9, 10, 12, 15, 20, 30,
        9, 9, 10, 11, 13, 17, 22, 33,
        9, 9, 10, 12, 14, 18, 24, 36,
        9, 10, 12, 13, 16, 20, 26, 39,
        9, 10, 12, 14, 17, 21, 28, 42,
        9, 10, 13, 15, 18, 23, 30, 45,
        9, 10, 13, 16, 18, 24, 32, 48,
    ];

    private static ReadOnlySpan<byte> QuirkySizes =>
    [
        9, 9, 9, 9, 11, 14, 18, 28,
        9, 9, 9, 10, 12, 15, 20, 31,
        9, 9, 9, 11, 13, 17, 22, 34,
        9, 9, 10, 12, 14, 18, 24, 37,
        9, 9, 10, 13, 16, 20, 26, 40,
        9, 9, 11, 14, 17, 21, 28, 42,
        9, 10, 12, 15, 17, 23, 30, 45,
        9, 10, 13, 16, 18, 24, 32, 48,
    ];

    // The result is null for a word that is not in the table, such as "larger".
    public static int? FindIndex(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.XxSmall => 0,
            CssValueKeyword.XSmall => 1,
            CssValueKeyword.Small => 2,
            CssValueKeyword.Medium => MediumIndex,
            CssValueKeyword.Large => 4,
            CssValueKeyword.XLarge => 5,
            CssValueKeyword.XxLarge => 6,
            CssValueKeyword.XxxLarge or CssValueKeyword.WebkitXxxLarge => 7,
            _ => null,
        };
    }

    public static float GetSize(int index, float medium, bool isQuirksMode)
    {
        var row = (int)medium;
        if (row != medium || row is < MinimumMedium or > MaximumMedium)
        {
            return float.Max(Factors[index] * medium, 1);
        }

        var sizes = isQuirksMode
            ? QuirkySizes
            : StandardSizes;
        return sizes[((row - MinimumMedium) * SizeCount) + index];
    }

    public static float Enlarge(float size)
    {
        return (float)(size * RelativeFactor);
    }

    public static float Reduce(float size)
    {
        return (float)(size / RelativeFactor);
    }
}
