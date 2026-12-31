using HyperText.Layout.Text;

namespace HyperText.Layout.Formulas;

// A larger form of an operator, such as a parenthesis around a fraction. It is either a single
// glyph or consists of several ones.
internal sealed class StretchedSymbol
{
    // The glyphs with their places relative to the start of the symbol on the baseline
    public ShapedText Text { get; }

    public float Width { get; }

    // How far the visible part is above and below the baseline
    public float Ascent { get; }

    public float Descent { get; }

    // How much the upper part of the symbol leans to the right
    public float ItalicCorrection { get; }

    public StretchedSymbol(ShapedText text, float width, float ascent, float descent, float italicCorrection)
    {
        Text = text;
        Width = width;
        Ascent = ascent;
        Descent = descent;
        ItalicCorrection = italicCorrection;
    }
}
