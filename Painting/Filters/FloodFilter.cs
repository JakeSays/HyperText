using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Filters;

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
