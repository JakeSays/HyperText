using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Filters;

// Calculates a sum of both inputs, of their product, and of a constant.
internal sealed class ArithmeticFilter : PaintFilter
{
    // The factors for the product, for the first input and for the second one. The last number is
    // the constant.
    public Vector4 Factors { get; }

    // Whether the opacity limits all channels of the result. Another calculation can also use the
    // colors beyond this limit.
    public bool HasValidColors { get; }

    public ArithmeticFilter(PaintFilter? foreground, PaintFilter? background, Vector4 factors, bool hasValidColors, PaintRect? area)
        : base([foreground, background], area, factors.W > 0)
    {
        Factors = factors;
        HasValidColors = hasValidColors;
    }
}
