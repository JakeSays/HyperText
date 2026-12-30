using HyperText.Painting.Display;

namespace HyperText.Painting.Svg;

// The colors of letters or of the lines around them
internal sealed class SvgTextPaint
{
    public SvgFill Fill { get; }

    // The line around the letters, or null if their inside has the color
    public StrokeStyle? Stroke { get; }

    public SvgTextPaint(SvgFill fill, StrokeStyle? stroke)
    {
        Fill = fill;
        Stroke = stroke;
    }
}
