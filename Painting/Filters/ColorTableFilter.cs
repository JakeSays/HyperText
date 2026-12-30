using System.Collections.Immutable;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Replaces the value of each channel with the one in a table.
internal sealed class ColorTableFilter : PaintFilter
{
    // Each table has 256 values.
    public ImmutableArray<byte> Red { get; }

    public ImmutableArray<byte> Green { get; }

    public ImmutableArray<byte> Blue { get; }

    public ImmutableArray<byte> Alpha { get; }

    public ColorTableFilter(
        PaintFilter? input,
        ImmutableArray<byte> red,
        ImmutableArray<byte> green,
        ImmutableArray<byte> blue,
        ImmutableArray<byte> alpha,
        PaintRect? area)
        : base([input], area, alpha[0] > 0)
    {
        Red = red;
        Green = green;
        Blue = blue;
        Alpha = alpha;
    }
}
