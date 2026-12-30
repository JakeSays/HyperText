using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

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
