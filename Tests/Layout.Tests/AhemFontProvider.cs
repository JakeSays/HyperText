using System;
using System.Collections.Immutable;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Text;
using Std.Html.Style;

namespace Std.Html.Layout.Tests;

// The sizes of the font Ahem, which the tests of browsers use: each character is a square with the height of the font. The
// results are the same as those of Chrome with this font.
internal sealed class AhemFontProvider : FontProvider
{
    private const float AscentRatio = 0.8f;
    private const float DescentRatio = 0.2f;

    public override FontMetrics GetMetrics(ComputedStyle style)
    {
        var size = GetFontSize(style);
        var ascent = MathF.Round(size * AscentRatio, MidpointRounding.AwayFromZero);
        var descent = MathF.Round(size * DescentRatio, MidpointRounding.AwayFromZero);
        return new FontMetrics(
            LayoutUnit.FromPixels(ascent),
            LayoutUnit.FromPixels(descent),
            LayoutUnit.FromPixels(ascent + descent),
            size * AscentRatio,
            GetAdvance(style) / (float)ShapedText.AdvancePartsPerPixel,
            size,
            size,
            MathF.Round(size, MidpointRounding.AwayFromZero));
    }

    public override ShapedText Shape(string text, int start, int end, ComputedStyle style, bool isRightToLeft)
    {
        var width = GetAdvance(style);
        var glyphs = new ShapedGlyph[end - start];
        for (var i = 0; i < glyphs.Length; i++)
        {
            var character = isRightToLeft
                ? end - 1 - i
                : start + i;
            var advance = IsInvisible(text[character])
                ? 0
                : width;
            glyphs[i] = new ShapedGlyph(text[character], advance, character, true);
        }

        var run = new GlyphRun(this, GetMetrics(style), false, glyphs, null);
        return new ShapedText(start, end, isRightToLeft, ImmutableArray.Create(new GlyphPart(run)));
    }

    public override string GetHyphen(ComputedStyle style)
    {
        return "-";
    }

    public override string GetEllipsis(ComputedStyle style)
    {
        return "\u2026";
    }

    // The width of a character. The font library works with 64ths of a pixel, and with a scale that it rounds.
    private static int GetAdvance(ComputedStyle style)
    {
        const int SizePartsPerPixel = 64;
        const long UnitsPerSquare = 1000;
        var size = (long)(GetFontSize(style) * SizePartsPerPixel);
        var scale = ((size * ShapedText.AdvancePartsPerPixel) + (UnitsPerSquare / 2)) / UnitsPerSquare;
        return (int)(((UnitsPerSquare * scale) + (SizePartsPerPixel / 2)) / SizePartsPerPixel);
    }

    // Chromium only uses two digits after the decimal point.
    private static float GetFontSize(ComputedStyle style)
    {
        const float Precision = 100;
        return MathF.Truncate(style.Font.FontSize * Precision) / Precision;
    }

    private static bool IsInvisible(char character)
    {
        return character is '\u00AD' or (>= '\u200B' and <= '\u200F') or (>= '\u202A' and <= '\u202E') or (>= '\u2060' and <= '\u2069');
    }
}
