using HyperText.Layout.Formulas;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Text;

// Provides the fonts for the layout. The part that draws text derives from this class, and so do tests with simple sizes.
internal abstract class FontProvider
{
    public abstract FontMetrics GetMetrics(ComputedStyle style);

    // The width of a space for the distance between tab stops. If the first font lacks a space, the next one with a space counts.
    public virtual float GetTabSpaceWidth(ComputedStyle style)
    {
        return GetMetrics(style).SpaceWidth;
    }

    // Turns a part of a text into glyphs. The rest of the text is the context, on which the form of some letters depends.
    public abstract ShapedText Shape(string text, int start, int end, ComputedStyle style, bool isRightToLeft, LineEdges edges = LineEdges.None);

    // The rectangle around the visible parts of all glyphs. The start of the text on the baseline is at zero.
    public abstract LogicalRect FindInk(ShapedText text);

    // Remembers glyphs from now on, because the document changes and most of its text stays the same.
    public virtual void KeepShapes()
    {
    }

    // The space between an ideograph and another letter: an eighth of the width of an ideograph
    public abstract float GetAutomaticSpacing(ComputedStyle style);

    // How far the lines below and above a text are from its baseline, but not those through the text
    public abstract LineMetrics MeasureDecorations(ComputedStyle style);

    // The class of a character, which can depend on the font
    public abstract PunctuationKind GetPunctuationKind(ComputedStyle style, char character);

    // The hyphen at the end of a line that ends within a word. The font may lack the usual character for it.
    public abstract string GetHyphen(ComputedStyle style);

    // The sign for the missing part of a line that is cut off
    public abstract string GetEllipsis(ComputedStyle style);

    // The mark for the characters of a text with this style. Its font is half as large as that of the text.
    public abstract EmphasisMark GetEmphasisMark(ComputedStyle style, string sign);

    // What the first font of the style tells about formulas
    public abstract FormulaFont GetFormulaFont(ComputedStyle style);
}
