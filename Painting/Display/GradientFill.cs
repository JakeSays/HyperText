using System.Collections.Immutable;
using HyperText.Layout.Gradients;

namespace HyperText.Painting.Display;

// Colors that change from one place to another.
internal abstract class GradientFill : PaintFill
{
    // The stops in the order of their positions
    public ImmutableArray<GradientStop> Stops { get; }

    public GradientSpread Spread { get; }

    protected GradientFill(ImmutableArray<GradientStop> stops, GradientSpread spread)
    {
        Stops = stops;
        Spread = spread;
    }

    // The same gradient with other colors
    public abstract GradientFill WithStops(ImmutableArray<GradientStop> stops);
}
