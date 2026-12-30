using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// A step with a visible result. If its area is outside of the window, the painter leaves it out.
internal abstract class DrawingStep : PaintStep
{
    public PaintRect Bounds { get; }

    // Whether a pixel at an edge gets a mixture of both colors
    public bool HasSoftEdges { get; }

    protected DrawingStep(PaintRect bounds, bool hasSoftEdges = true)
    {
        Bounds = bounds;
        HasSoftEdges = hasSoftEdges;
    }

    // The area that a blurred shape needs. Farther away, the color is not visible anymore.
    protected static PaintRect AddBlur(PaintRect bounds, float blur)
    {
        const float VisibleDistance = 3;
        return blur > 0
            ? bounds.Expand(blur * VisibleDistance)
            : bounds;
    }
}
