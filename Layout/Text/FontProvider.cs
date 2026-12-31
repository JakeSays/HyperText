using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Decorations;
using HyperText.Layout.Formulas;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Text;

// Provides the fonts for the layout. The part that draws text derives from this class, and so do
// tests with simple sizes.
internal abstract class FontProvider
{
    public abstract FontMetrics GetMetrics(ComputedStyle style);

    // The width of a space for the distance between tab stops. If the first font lacks a space, the
    // next one with a space counts.
    public virtual float GetTabSpaceWidth(ComputedStyle style)
    {
        return GetMetrics(style).SpaceWidth;
    }

    // Turns a part of a text into glyphs. The rest of the text is the context, on which the form of
    // some letters depends.
    public abstract ShapedText Shape(string text, int start, int end, ComputedStyle style, bool isRightToLeft, LineEdges edges = LineEdges.None);

    // The rectangle around the visible parts of all glyphs. The start of the text on the baseline
    // is at zero.
    public abstract PaintRect FindInkBounds(ShapedText text);

    // The same rectangle in the units of the layout
    public LogicalRect FindInk(ShapedText text)
    {
        var bounds = FindInkBounds(text);
        var start = new LogicalOffset(LayoutUnit.Floor(bounds.Left), LayoutUnit.Floor(bounds.Top));
        return new LogicalRect(start, new LogicalSize(LayoutUnit.Ceiling(bounds.Right) - start.Inline, LayoutUnit.Ceiling(bounds.Bottom) - start.Block));
    }

    // Finds where letters are visible between two heights, which are distances from the baseline.
    // Each result contains the left and the right end. Upright glyphs do not count, and neither do
    // ideographs without the last argument.
    public virtual List<Vector2> FindIntersections(ShapedText text, float top, float bottom, bool includesIdeographs)
    {
        return [];
    }

    // Whether the angle of the letters is negative. As in Chrome, such letters only exist in
    // vertical lines.
    public virtual bool HasNegativeSlant(ComputedStyle style)
    {
        return false;
    }

    // Remembers glyphs from now on, because the document changes and most of its text stays the
    // same.
    public virtual void KeepShapes()
    {
    }

    // The space between an ideograph and another letter: an eighth of the width of an ideograph
    public abstract float GetAutomaticSpacing(ComputedStyle style);

    // The sizes of the first font for lines below, above and through a text
    public abstract DecorationMetrics GetDecorationMetrics(ComputedStyle style);

    // How far the lines below and above a text are from its baseline, but not those through the
    // text
    public LineMetrics MeasureDecorations(ComputedStyle style)
    {
        if (DecorationPlacer.MeasureLines(style.Text.Decorations, new DecoratingBox(default, style, this)) is not { } bounds)
        {
            return default;
        }

        var ascent = GetMetrics(style).GetTextMetrics(style.HasCentralBaseline).Ascent;
        return new LineMetrics(
            (ascent - LayoutUnit.Floor(bounds.Top)).ClampNegativeToZero(),
            (LayoutUnit.Ceiling(bounds.Bottom) - ascent).ClampNegativeToZero());
    }

    // The class of a character, which can depend on the font
    public abstract PunctuationKind GetPunctuationKind(ComputedStyle style, char character);

    // The hyphen at the end of a line that ends within a word. The font may lack the usual
    // character for it.
    public abstract string GetHyphen(ComputedStyle style);

    // The sign for the missing part of a line that is cut off
    public abstract string GetEllipsis(ComputedStyle style);

    // The mark for the characters of a text with this style. Its font is half as large as that of
    // the text.
    public abstract EmphasisMark GetEmphasisMark(ComputedStyle style, string sign);

    // The data about formulas in the first font of the style
    public abstract FormulaFont GetFormulaFont(ComputedStyle style);
}
