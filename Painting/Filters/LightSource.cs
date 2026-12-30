using System;
using System.Numerics;

namespace HyperText.Painting.Filters;

// Where the light of a lighting effect comes from
internal sealed class LightSource
{
    private const float MaximumConeAngle = 90;

    public LightSourceKind Kind { get; }

    // The place of the light, or its direction if it is far away.
    public Vector3 Position { get; }

    // The place in the middle of the cone
    public Vector3 Target { get; }

    // How much of the light is in the middle of the cone
    public float Focus { get; }

    // The angle between the middle and the edge of the cone, in degrees
    public float ConeAngle { get; }

    private LightSource(LightSourceKind kind, Vector3 position, Vector3 target = default, float focus = 0, float coneAngle = 0)
    {
        Kind = kind;
        Position = position;
        Target = target;
        Focus = focus;
        ConeAngle = coneAngle;
    }

    // Both angles are in degrees. The second one is the height above the image.
    public static LightSource CreateDistant(float azimuth, float elevation)
    {
        var (azimuthSine, azimuthCosine) = MathF.SinCos(float.DegreesToRadians(azimuth));
        var (elevationSine, elevationCosine) = MathF.SinCos(float.DegreesToRadians(elevation));
        return new LightSource(
            LightSourceKind.Distant,
            new Vector3(azimuthCosine * elevationCosine, azimuthSine * elevationCosine, elevationSine));
    }

    public static LightSource CreatePoint(Vector3 position)
    {
        return new LightSource(LightSourceKind.Point, position);
    }

    public static LightSource CreateSpot(Vector3 position, Vector3 target, float focus, float coneAngle)
    {
        var hasCone = coneAngle is not 0 and >= -MaximumConeAngle and <= MaximumConeAngle;
        var usedAngle = hasCone
            ? coneAngle
            : MaximumConeAngle;
        return new LightSource(LightSourceKind.Spot, position, target, focus, usedAngle);
    }
}
