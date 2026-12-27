using System.Numerics;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Display;

// Draws a straight line, which can consist of dashes or dots.
internal sealed class LineStep : DrawingStep
{
    public Vector2 Start { get; }

    public Vector2 End { get; }

    public float Width { get; }

    public DashPattern? Dashes { get; }

    public PaintColor Color { get; }

    public LineStep(Vector2 start, Vector2 end, float width, DashPattern? dashes, PaintColor color)
        : base(FindBounds(start, end, width))
    {
        Start = start;
        End = end;
        Width = width;
        Dashes = dashes;
        Color = color;
    }

    private static PaintRect FindBounds(Vector2 start, Vector2 end, float width)
    {
        var minimum = Vector2.Min(start, end);
        var maximum = Vector2.Max(start, end);
        return new PaintRect(minimum.X, minimum.Y, maximum.X, maximum.Y).Expand((width / 2) + 1);
    }
}
