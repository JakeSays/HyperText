using System.Numerics;

namespace Std.Html.Painting.Display;

// Limits the next steps to the area between several points.
internal sealed class PolygonClipStep : PaintStep
{
    public Vector2[] Points { get; }

    // Without soft edges, two areas with the same color meet without a visible line between them.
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
