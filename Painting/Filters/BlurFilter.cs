using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

internal sealed class BlurFilter : PaintFilter
{
    // The standard deviation in both directions
    public Vector2 Deviation { get; }

    public BlurFilter(PaintFilter? input, Vector2 deviation, PaintRect? area = null)
        : base([input], area)
    {
        Deviation = deviation;
    }

    protected override PaintRect Extend(PaintRect source)
    {
        return AddBlur(source, Deviation);
    }
}
