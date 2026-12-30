using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// Limits the next steps to a shape, or to everything outside of it.
internal sealed class ClipStep : PaintStep
{
    public RoundedRect Shape { get; }

    public bool IsInverted { get; }

    // Whether a pixel at the edge is partly visible if only a part of it is in the shape
    public bool HasSoftEdges { get; }

    public ClipStep(RoundedRect shape, bool isInverted, bool hasSoftEdges)
    {
        Shape = shape;
        IsInverted = isInverted;
        HasSoftEdges = hasSoftEdges;
    }
}
