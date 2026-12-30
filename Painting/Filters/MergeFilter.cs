using System.Collections.Immutable;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Draws all inputs on top of each other. The last one is the highest.
internal sealed class MergeFilter : PaintFilter
{
    public MergeFilter(ImmutableArray<PaintFilter?> inputs, PaintRect? area)
        : base(inputs, area)
    {
    }
}
