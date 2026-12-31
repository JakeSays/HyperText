using System.Numerics;

namespace HyperText.Layout.Svg;

// A corner of a shape where a symbol can be.
internal readonly struct SvgMarkerPosition
{
    public Vector2 Point { get; }

    // The direction of the line in degrees. At a corner, this is the middle between both
    // directions.
    public float Angle { get; }

    public SvgMarkerPosition(Vector2 point, float angle)
    {
        Point = point;
        Angle = angle;
    }
}
