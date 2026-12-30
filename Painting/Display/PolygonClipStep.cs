using System.Numerics;

namespace HyperText.Painting.Display;

// Limits the next steps to the area between several points.
internal sealed class PolygonClipStep : PaintStep
{
    public Vector2[] Points { get; }

    // If the edges are not soft, the line between two areas with the same color is not visible.
    public bool HasSoftEdges { get; }

    // Whether the next steps are only visible outside of the area.
    public bool IsInverted { get; }

    public PolygonClipStep(Vector2[] points, bool hasSoftEdges, bool isInverted)
    {
        Points = points;
        HasSoftEdges = hasSoftEdges;
        IsInverted = isInverted;
    }
}
