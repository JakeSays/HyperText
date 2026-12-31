using System.Numerics;

namespace HyperText.Layout.Paths;

// A line at the edge of an area. The start is always above the end.
internal sealed class AreaEdge
{
    private readonly double _x;
    private readonly double _slope;

    public double Top { get; }

    public double Bottom { get; }

    // The number of the shape with this edge
    public int Shape { get; }

    // 1 if the direction of the path is downward here, or -1
    public int Winding { get; }

    // Both points have different heights.
    public AreaEdge(Vector2 start, Vector2 end, int shape)
    {
        var isDownward = start.Y < end.Y;
        var upper = isDownward
            ? start
            : end;
        var lower = isDownward
            ? end
            : start;
        Winding = isDownward
            ? 1
            : -1;
        Shape = shape;
        Top = upper.Y;
        Bottom = lower.Y;
        _x = upper.X;
        _slope = ((double)lower.X - upper.X) / (Bottom - Top);
    }

    public double FindX(double y)
    {
        return _x + ((y - Top) * _slope);
    }
}
