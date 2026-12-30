using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Fills the area with a color.
internal sealed class FloodFilter : PaintFilter
{
    public PaintColor Color { get; }

    public FloodFilter(PaintColor color, PaintRect? area)
        : base([], area, true)
    {
        Color = color;
    }

    // Hides everything.
    public static FloodFilter CreateTransparent(PaintRect? area)
    {
        return new FloodFilter(default, area);
    }
}
