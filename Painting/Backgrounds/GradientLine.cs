using System.Numerics;

namespace HyperText.Painting.Backgrounds;

// The line of a linear gradient. The first color is at its start, and the last one at its end.
internal readonly struct GradientLine
{
    public Vector2 Start { get; }

    public Vector2 End { get; }

    public GradientLine(Vector2 start, Vector2 end)
    {
        Start = start;
        End = end;
    }
}
