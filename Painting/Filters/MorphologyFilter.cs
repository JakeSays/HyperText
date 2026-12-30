using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Makes shapes thinner or thicker.
internal sealed class MorphologyFilter : PaintFilter
{
    public Vector2 Radius { get; }

    // Whether the shapes become thicker.
    public bool IsDilation { get; }

    public MorphologyFilter(PaintFilter? input, Vector2 radius, bool isDilation, PaintRect? area)
        : base([input], area)
    {
        Radius = radius;
        IsDilation = isDilation;
    }
}
