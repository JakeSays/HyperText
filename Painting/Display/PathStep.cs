using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Display;

// Fills a path, or draws a line along it.
internal sealed class PathStep : DrawingStep
{
    public PaintPath Path { get; }

    public PaintFill Fill { get; }

    public float Opacity { get; }

    // The line, or null to fill the path
    public StrokeStyle? Stroke { get; }

    public override DisplayList? InnerDrawing => Fill.Drawing;

    public PathStep(PaintPath path, PaintFill fill, float opacity, StrokeStyle? stroke, bool hasSoftEdges)
        : base(FindBounds(path, stroke), hasSoftEdges)
    {
        Path = path;
        Fill = fill;
        Opacity = opacity;
        Stroke = stroke;
    }

    private static PaintRect FindBounds(PaintPath path, StrokeStyle? stroke)
    {
        return path.FindBounds().Expand((stroke?.Extent ?? 0) + 1);
    }
}
