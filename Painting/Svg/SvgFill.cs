using HyperText.Painting.Display;

namespace HyperText.Painting.Svg;

// The colors of a shape or of its line
internal sealed class SvgFill
{
    public PaintFill Fill { get; }

    public float Opacity { get; }

    public SvgFill(PaintFill fill, float opacity)
    {
        Fill = fill;
        Opacity = opacity;
    }
}
