using System.Numerics;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Adds a shadow behind the input.
internal sealed class ShadowFilter : PaintFilter
{
    public Vector2 Offset { get; }

    public Vector2 Deviation { get; }

    public PaintColor Color { get; }

    public ShadowFilter(PaintFilter? input, Vector2 offset, Vector2 deviation, PaintColor color, PaintRect? area = null)
        : base([input], area)
    {
        Offset = offset;
        Deviation = deviation;
        Color = color;
    }

    protected override PaintRect Extend(PaintRect source)
    {
        return source.Unite(AddBlur(source.Move(Offset.X, Offset.Y), Deviation));
    }
}
