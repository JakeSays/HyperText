using HyperText.Layout.Geometry;
using HyperText.Layout.Text;

namespace HyperText.Layout.Formulas;

// What the layout of formulas needs to know about the first font of a style. The part that draws
// text derives from this class, and so do tests with simple sizes.
internal abstract class FormulaFont
{
    // The thickness of a line below text, or zero if the font does not contain it. It replaces most
    // of the other sizes in usual fonts.
    public abstract float UnderlineThickness { get; }

    // The size in pixels, or a factor for the constants with "Percent" in their names. The result
    // is null for a usual font.
    public abstract float? FindConstant(FormulaConstant constant);

    // Whether the font itself has the character. Another font could not be combined with its parts.
    public abstract bool HasGlyph(int character);

    // The height of the visible part of a character in its usual size
    public abstract float MeasureHeight(int character);

    // How far the visible parts of a text are above and below the baseline
    public abstract LineMetrics MeasureText(string text, bool isRightToLeft);

    // Finds the smallest form of a character that has at least this height or width. If all of them
    // are smaller, the result is the largest one.
    public abstract StretchedSymbol Stretch(int character, bool isVertical, bool isRightToLeft, float size);

    // The widths of all forms with different heights
    public abstract MinMaxSizes MeasureWidths(int character, bool isRightToLeft);
}
