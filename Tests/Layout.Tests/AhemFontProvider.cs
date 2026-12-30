using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Formulas;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Tests;

// The sizes of the font Ahem, which the tests of browsers use: each character is a square with the height of the font. The
// results are the same as those of Chrome with this font.
internal sealed class AhemFontProvider : FontProvider
{
    private const float AscentRatio = 0.8f;
    private const float DescentRatio = 0.2f;

    // Lines stay the same as long as their glyphs refer to the same fonts.
    private readonly Dictionary<float, AhemFont> _fonts = [];

    public override FontMetrics GetMetrics(ComputedStyle style)
    {
        var size = GetFontSize(style);
        var ascent = MathF.Round(size * AscentRatio, MidpointRounding.AwayFromZero);
        var descent = MathF.Round(size * DescentRatio, MidpointRounding.AwayFromZero);
        return new FontMetrics(
            LayoutUnit.FromPixels(ascent),
            LayoutUnit.FromPixels(descent),
            LayoutUnit.FromPixels(ascent + descent),
            GetSquareMetrics(size),
            size * AscentRatio,
            size * AscentRatio,
            GetAdvance(style) / (float)ShapedText.AdvancePartsPerPixel,
            size,
            size,
            MathF.Round(size, MidpointRounding.AwayFromZero));
    }

    public override ShapedText Shape(string text, int start, int end, ComputedStyle style, bool isRightToLeft, LineEdges edges = LineEdges.None)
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

        var size = GetFontSize(style);
        if (!_fonts.TryGetValue(size, out var font))
        {
            font = new AhemFont(size);
            _fonts.Add(size, font);
        }

        var run = new GlyphRun(font, GetMetrics(style), false, glyphs, null);
        return new ShapedText(start, end, isRightToLeft, ImmutableArray.Create(new GlyphPart(run)));
    }

    // Each letter fills its square. The letter "p" only has the part below the baseline.
    public override LogicalRect FindInk(ShapedText text)
    {
        var left = float.MaxValue;
        var right = float.MinValue;
        var top = 0f;
        var bottom = 0f;
        var position = 0f;
        foreach (var part in text.Parts)
        {
            var size = ((AhemFont)part.Run.Font!).Size;
            foreach (var glyph in part.Glyphs)
            {
                var advance = glyph.Advance / (float)ShapedText.AdvancePartsPerPixel;
                if (advance > 0 && glyph.Index is not ' ' and not '\u00A0')
                {
                    // The font library measures whole pixels, and moves the horizontal edges to the nearest pixel.
                    left = MathF.Min(left, position);
                    right = MathF.Max(right, position + MathF.Ceiling(size));
                    bottom = MathF.Max(bottom, MathF.Round(size * DescentRatio));
                    top = glyph.Index is 'p'
                        ? top
                        : MathF.Min(top, -MathF.Round(size * AscentRatio));
                }

                position += advance;
            }
        }

        if (left > right)
        {
            return default;
        }

        var start = new LogicalOffset(LayoutUnit.Floor(left), LayoutUnit.Floor(top));
        return new LogicalRect(start, new LogicalSize(LayoutUnit.Ceiling(right) - start.Inline, LayoutUnit.Ceiling(bottom) - start.Block));
    }

    public override float GetAutomaticSpacing(ComputedStyle style)
    {
        const float Part = 8;
        return GetFontSize(style) / Part;
    }

    // The tests do not have annotations at decorated text.
    public override LineMetrics MeasureDecorations(ComputedStyle style)
    {
        return default;
    }

    public override PunctuationKind GetPunctuationKind(ComputedStyle style, char character)
    {
        return AsianPunctuation.GetKind(character);
    }

    public override string GetHyphen(ComputedStyle style)
    {
        return "-";
    }

    public override string GetEllipsis(ComputedStyle style)
    {
        return "\u2026";
    }

    public override EmphasisMark GetEmphasisMark(ComputedStyle style, string sign)
    {
        var size = MathF.Round(GetFontSize(style) / 2, MidpointRounding.AwayFromZero);
        return new EmphasisMark(sign, GetSquareMetrics(size), null, 0, GlyphPose.Turned);
    }

    public override FormulaFont GetFormulaFont(ComputedStyle style)
    {
        return new AhemFormulaFont(this, style);
    }

    private static LineMetrics GetSquareMetrics(float size)
    {
        var ascent = LayoutUnit.Round(size * AscentRatio);
        return new LineMetrics(ascent, LayoutUnit.Round(size) - ascent);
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

    private sealed class AhemFont
    {
        public float Size { get; }

        public AhemFont(float size)
        {
            Size = size;
        }
    }
}
