using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Lights a surface whose height is the opacity of the input.
internal sealed class LightingFilter : PaintFilter
{
    public LightSource Source { get; }

    public PaintColor Color { get; }

    // The height of the surface for a pixel that is opaque
    public float SurfaceScale { get; }

    // How much of the light the surface reflects
    public float Reflection { get; }

    // How sharp the reflections are, or null for a dull surface
    public float? Shininess { get; }

    public LightingFilter(
        PaintFilter? input,
        LightSource source,
        PaintColor color,
        float surfaceScale,
        float reflection,
        float? shininess,
        PaintRect? area)
        : base([input], area, true)
    {
        Source = source;
        Color = color;
        SurfaceScale = surfaceScale;
        Reflection = reflection;
        Shininess = shininess;
    }
}
