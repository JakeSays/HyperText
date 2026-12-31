using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Text;

// The sizes of the first font of a style. The font provider rounds the ascent and the descent to
// whole pixels.
internal sealed class FontMetrics
{
    // The upper and the lower part of a square with the size of the font. Most fonts are higher
    // than this square.
    private readonly LineMetrics _square;

    public LayoutUnit Ascent { get; }

    public LayoutUnit Descent { get; }

    // The usual distance between two baselines
    public LayoutUnit LineSpacing { get; }

    // The height of the letter "x"
    public float XHeight { get; }

    // The height of capital letters, or zero if the font does not define it
    public float CapHeight { get; }

    public float SpaceWidth { get; }

    // The width of the digit "0"
    public float ZeroWidth { get; }

    // These two only serve to compute the size of a text field.
    public float AverageCharacterWidth { get; }

    public float MaximumCharacterWidth { get; }

    private LayoutUnit Height => Ascent + Descent;

    public FontMetrics(
        LayoutUnit ascent,
        LayoutUnit descent,
        LayoutUnit lineSpacing,
        LineMetrics square,
        float xHeight,
        float capHeight,
        float spaceWidth,
        float zeroWidth,
        float averageCharacterWidth,
        float maximumCharacterWidth)
    {
        _square = square;
        CapHeight = capHeight;
        ZeroWidth = zeroWidth;
        AverageCharacterWidth = averageCharacterWidth;
        MaximumCharacterWidth = maximumCharacterWidth;
        Ascent = ascent;
        Descent = descent;
        LineSpacing = lineSpacing;
        XHeight = xHeight;
        SpaceWidth = spaceWidth;
    }

    // Whether both are for the same font in the same size, as far as this is visible in the sizes.
    public bool IsEqual(FontMetrics other)
    {
        return this == other
            || (Ascent == other.Ascent
                && Descent == other.Descent
                && LineSpacing == other.LineSpacing
                && XHeight == other.XHeight
                && SpaceWidth == other.SpaceWidth
                && AverageCharacterWidth == other.AverageCharacterWidth);
    }

    // Replaces the upper or the lower limit by the one that the property "text-box-edge" selects.
    // In lines that run down, the distances start in the middle of the font.
    public LineMetrics TrimEdges(LineMetrics metrics, ComputedStyle style, bool trimsOver, bool trimsUnder)
    {
        var text = GetTextMetrics(style.HasCentralBaseline);
        var distance = text.Ascent.ToSingle() - Ascent.ToSingle();
        var over = CssValueKeyword.Text;
        var under = CssValueKeyword.Text;
        if (style.Text.TextBoxEdge is CssListValue { Values: [CssKeywordValue first, CssKeywordValue second] })
        {
            over = first.Keyword;
            under = second.Keyword;
        }

        if (trimsOver)
        {
            metrics.Ascent = over switch
            {
                CssValueKeyword.Text => text.Ascent,
                CssValueKeyword.Cap => LayoutUnit.Round(CapHeight + distance),
                CssValueKeyword.Ex => LayoutUnit.Round(XHeight + distance),
                _ => throw new InvalidOperationException("The upper edge of the property \"text-box-edge\" is not defined."),
            };
        }

        if (trimsUnder)
        {
            metrics.Descent = under switch
            {
                CssValueKeyword.Text => text.Descent,
                CssValueKeyword.Alphabetic => -LayoutUnit.Round(distance),
                _ => throw new InvalidOperationException("The lower edge of the property \"text-box-edge\" is not defined."),
            };
        }

        return metrics;
    }

    // The distance that the upper left corner of an inline element moves because of the property
    // "text-box-trim". It is at the upper or at the lower edge of the letters, depending on the
    // direction of the lines.
    public LayoutUnit GetTrimmedDistance(ComputedStyle style)
    {
        var trims = style.TextBoxTrims;
        if (trims is TextBoxTrims.None)
        {
            return LayoutUnit.Zero;
        }

        var text = GetTextMetrics(style.HasCentralBaseline);
        if (style.Direction.WritingMode is CssValueKeyword.HorizontalTb or CssValueKeyword.SidewaysLr)
        {
            return trims.HasFlag(TextBoxTrims.Start)
                ? text.Ascent - TrimEdges(text, style, true, false).Ascent
                : LayoutUnit.Zero;
        }

        var lowerEdge = style.Direction.HasFlippedLines
            ? TextBoxTrims.Start
            : TextBoxTrims.End;
        return trims.HasFlag(lowerEdge)
            ? text.Descent - TrimEdges(text, style, false, true).Descent
            : LayoutUnit.Zero;
    }

    // The height of the characters alone. The space above and below them that most fonts contain
    // does not count.
    public LineMetrics GetSquareMetrics(bool hasCentralBaseline)
    {
        return hasCentralBaseline
            ? new LineMetrics(_square.Height - (_square.Height / 2), _square.Height / 2)
            : _square;
    }

    // The upper and the lower edge of the letters, which do not always lie on a whole pixel.
    public LineMetrics GetTextMetrics(bool hasCentralBaseline)
    {
        return hasCentralBaseline
            ? new LineMetrics(Height / 2, Height / 2)
            : new LineMetrics(Ascent, Descent);
    }

    // The space above and below the baseline. A baseline in the middle, for vertical lines, is also
    // on a whole pixel.
    public LineMetrics GetLineMetrics(bool hasCentralBaseline)
    {
        if (!hasCentralBaseline)
        {
            return new LineMetrics(Ascent, Descent);
        }

        var descent = LayoutUnit.FromPixels(Height.ToInteger() / 2);
        return new LineMetrics(Height - descent, descent);
    }
}
