using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Filters;

// Adds a drawing, which does not depend on the layer.
internal sealed class DrawingFilter : PaintFilter
{
    public DisplayList Drawing { get; }

    public DrawingFilter(DisplayList drawing, PaintRect? area)
        : base([], area, true, drawing.ShapeCount + 1)
    {
        Drawing = drawing;
    }
}
