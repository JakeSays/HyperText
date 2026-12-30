using HyperText.Css;

namespace HyperText.Painting.Text;

// How a line at a text looks, apart from its place and its color.
internal readonly struct DecorationLine
{
    // Whether the line is solid, double, dotted, dashed or wavy.
    public CssValueKeyword Style { get; }

    // The distance of the second line of a double one
    public float DoubleOffset { get; }

    public float WaveOffset { get; }

    // The part of the wave that is before this text, because the line starts at an earlier one
    public float WaveShift { get; }

    public DecorationLine(CssValueKeyword style, float doubleOffset, float waveOffset, float waveShift)
    {
        Style = style;
        DoubleOffset = doubleOffset;
        WaveOffset = waveOffset;
        WaveShift = waveShift;
    }
}
