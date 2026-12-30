using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// Draws a line along the edge of a shape. The edge is the middle of the line.
internal sealed class OutlineStep : DrawingStep
{
    public RoundedRect Shape { get; }

    public float Width { get; }

    public DashPattern? Dashes { get; }

    public PaintColor Color { get; }

    public OutlineStep(RoundedRect shape, float width, DashPattern? dashes, PaintColor color, bool hasSoftEdges)
        : base(shape.Rect.Expand((width / 2) + 1), hasSoftEdges)
    {
        Shape = shape;
        Width = width;
        Dashes = dashes;
        Color = color;
    }
}
