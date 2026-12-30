using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// Fills an area.
internal sealed class FillStep : DrawingStep
{
    public RoundedRect Shape { get; }

    public PaintFill Fill { get; }

    // The place of the corner of a gradient at the top left
    public Vector2 Origin { get; }

    // The standard deviation of the blur for a shadow, or zero
    public float Blur { get; }

    public override DisplayList? InnerDrawing => Fill.Drawing;

    public FillStep(RoundedRect shape, PaintFill fill, Vector2 origin, float blur = 0, bool hasSoftEdges = true)
        : base(AddBlur(shape.Rect, blur), hasSoftEdges)
    {
        Shape = shape;
        Fill = fill;
        Origin = origin;
        Blur = blur;
    }
}
