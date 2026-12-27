using System.Numerics;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Filters;

// Calculates a sum of both inputs, of their product, and of a constant.
internal sealed class ArithmeticFilter : PaintFilter
{
    // The factors for the product, for the first input and for the second one. The last number is the constant.
    public Vector4 Factors { get; }

    // Whether no channel can exceed the opacity in the result. Another calculation can also use the colors without this limit.
    public bool HasValidColors { get; }

    public ArithmeticFilter(PaintFilter? foreground, PaintFilter? background, Vector4 factors, bool hasValidColors, PaintRect? area)
        : base([foreground, background], area, factors.W > 0)
    {
        Factors = factors;
        HasValidColors = hasValidColors;
    }
}
