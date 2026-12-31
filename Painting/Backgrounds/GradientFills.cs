using System;
using System.Collections.Immutable;
using HyperText.Layout.Gradients;
using HyperText.Painting.Display;

namespace HyperText.Painting.Backgrounds;

// Turns the gradients of the layout into fills for the drawing code.
internal static class GradientFills
{
    public static PaintFill Create(Gradient gradient)
    {
        var stops = ImmutableArray.CreateBuilder<GradientStop>(gradient.Colors.Length);
        foreach (var color in gradient.Colors)
        {
            stops.Add(new GradientStop(color.Position, PaintColor.Create(color.Color)));
        }

        switch (gradient)
        {
            case PlainGradient plain:
                return new SolidFill(PaintColor.Create(plain.Color));
            case LinearGradient linear:
                return new LinearGradientFill(linear.Start, linear.End, stops.MoveToImmutable(), linear.Spread);
            case RadialGradient radial:
                return new RadialGradientFill(
                    radial.StartCenter,
                    radial.StartRadius,
                    radial.EndCenter,
                    radial.EndRadius,
                    radial.AspectRatio,
                    stops.MoveToImmutable(),
                    radial.Spread);
            case ConicGradient conic:
                return new ConicGradientFill(conic.Center, conic.Rotation, conic.StartAngle, conic.EndAngle, stops.MoveToImmutable(), conic.Spread);
            default:
                throw new ArgumentException("The kind of gradient is not defined.", nameof(gradient));
        }
    }
}
