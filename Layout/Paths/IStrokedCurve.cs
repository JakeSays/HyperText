using System.Numerics;

namespace HyperText.Layout.Paths;

// A curve that the area of a line can follow
internal interface IStrokedCurve
{
    // The point at a position between zero and one, and the direction of the curve there. Only the
    // direction of the vector counts, but not its length.
    public Vector2 FindPoint(float position, out Vector2 direction);
}
