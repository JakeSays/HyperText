using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

internal sealed class OffsetFilter : PaintFilter
{
    public Vector2 Offset { get; }

    public OffsetFilter(PaintFilter? input, Vector2 offset, PaintRect? area)
        : base([input], area)
    {
        Offset = offset;
    }

    protected override PaintRect Extend(PaintRect source)
    {
        return source.Move(Offset.X, Offset.Y);
    }
}
