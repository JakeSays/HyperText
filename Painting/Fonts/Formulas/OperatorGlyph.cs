using SkiaSharp;

namespace HyperText.Painting.Fonts.Formulas;

// A single glyph for an operator, with its size in pixels.
internal readonly struct OperatorGlyph
{
    public ushort Number { get; }

    // The distance to the next glyph
    public float Width { get; }

    // The visible part, relative to the start of the glyph on the baseline
    public SKRect Bounds { get; }

    // How much the upper part leans to the right
    public float ItalicCorrection { get; }

    public OperatorGlyph(ushort number, float width, SKRect bounds, float italicCorrection)
    {
        Number = number;
        Width = width;
        Bounds = bounds;
        ItalicCorrection = italicCorrection;
    }
}
