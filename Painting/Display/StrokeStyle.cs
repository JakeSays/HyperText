using System;
using System.Collections.Immutable;

namespace HyperText.Painting.Display;

// How to draw a line along a path.
internal sealed class StrokeStyle
{
    public const float DefaultMiterLimit = 4;

    public float Width { get; }

    public LineCap Cap { get; }

    public LineJoin Join { get; }

    // A sharp corner that is longer than this many widths of the line is cut off.
    public float MiterLimit { get; }

    // The lengths of the dashes and the gaps in turn, or empty for a continuous line. The count is even.
    public ImmutableArray<float> Dashes { get; }

    // Where in the pattern the line starts
    public float DashOffset { get; }

    // The size of the curves that replace the corners of the path, or zero
    public float CornerRadius { get; }

    // The largest distance of an edge of the line from the path
    public float Extent
    {
        get
        {
            const float SquareFactor = 1.4143f;
            var factor = Join is LineJoin.Miter
                ? MathF.Max(MiterLimit, SquareFactor)
                : SquareFactor;
            return Width / 2 * factor;
        }
    }

    public StrokeStyle(float width, float cornerRadius = 0)
        : this(width, LineCap.Butt, LineJoin.Miter, DefaultMiterLimit, [], 0)
    {
        CornerRadius = cornerRadius;
    }

    public StrokeStyle(float width, DashPattern? dashes)
        : this(width, LineCap.Butt, LineJoin.Miter, DefaultMiterLimit, [], 0)
    {
        if (dashes is { } pattern)
        {
            Dashes = [pattern.Length, pattern.Gap];
            Cap = pattern.IsRound
                ? LineCap.Round
                : LineCap.Butt;
        }
    }

    public StrokeStyle(float width, LineCap cap, LineJoin join, float miterLimit, ImmutableArray<float> dashes, float dashOffset)
    {
        Width = width;
        Cap = cap;
        Join = join;
        MiterLimit = miterLimit;
        Dashes = dashes;
        DashOffset = dashOffset;
    }

    // The same line, but continuous
    public StrokeStyle WithoutDashes()
    {
        return new StrokeStyle(Width, Cap, Join, MiterLimit, [], 0);
    }
}
