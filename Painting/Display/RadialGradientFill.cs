using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Gradients;

namespace HyperText.Painting.Display;

// A gradient between two circles. With different scales for the width and the height, they become
// ellipses.
internal sealed class RadialGradientFill : GradientFill
{
    public Vector2 StartCenter { get; }

    public float StartRadius { get; }

    public Vector2 EndCenter { get; }

    public float EndRadius { get; }

    // The width of the ellipse divided by its height
    public float AspectRatio { get; }

    public RadialGradientFill(
        Vector2 startCenter,
        float startRadius,
        Vector2 endCenter,
        float endRadius,
        float aspectRatio,
        ImmutableArray<GradientStop> stops,
        GradientSpread spread)
        : base(stops, spread)
    {
        StartCenter = startCenter;
        StartRadius = startRadius;
        EndCenter = endCenter;
        EndRadius = endRadius;
        AspectRatio = aspectRatio;
    }

    public override GradientFill WithStops(ImmutableArray<GradientStop> stops)
    {
        return new RadialGradientFill(StartCenter, StartRadius, EndCenter, EndRadius, AspectRatio, stops, Spread);
    }
}
