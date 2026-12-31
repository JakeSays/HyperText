using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Filters;

// A calculation with the pixels of a layer. The inputs are the results of other filters. All
// lengths are in the coordinates in which the layer starts.
internal abstract class PaintFilter
{
    // Far beyond every limit, but small enough that the sum of two weights still fits into its type
    private const long MaximumWeight = long.MaxValue / 2;

    // Several filters can share an input. The value null stands for the pixels of the layer itself.
    public ImmutableArray<PaintFilter?> Inputs { get; }

    // The area of the result, or null if it does not have a limit.
    public PaintRect? Area { get; }

    // How often filters are used in total. A short chain is enough for billions, if each filter
    // uses the one before it twice.
    public long Weight { get; }

    // The longest way from this filter to the layer
    public int Depth { get; }

    // Whether the result can be visible even if the layer is empty.
    public bool HasOwnContent { get; }

    // The result can be limited to the places where the layer has pixels, even if one of the inputs
    // is a drawing.
    protected PaintFilter(
        ImmutableArray<PaintFilter?> inputs,
        PaintRect? area,
        bool hasOwnContent = false,
        long weight = 1,
        bool isLimitedToLayer = false)
    {
        Inputs = inputs;
        Area = area;
        HasOwnContent = hasOwnContent;
        Weight = weight;
        foreach (var input in inputs)
        {
            if (input is not null)
            {
                Weight = long.Min(Weight + input.Weight, MaximumWeight);
                Depth = int.Max(Depth, input.Depth + 1);
                HasOwnContent |= input.HasOwnContent && !isLimitedToLayer;
            }
        }
    }

    // The area where the result can be visible, if the pixels of the layer are only in the given
    // one.
    public PaintRect FindBounds(PaintRect source)
    {
        const long MaximumMeasuredWeight = 100;
        if (Area is { } area)
        {
            return area;
        }

        if (HasOwnContent || Weight > MaximumMeasuredWeight)
        {
            return PaintRect.Everything;
        }

        var bounds = default(PaintRect);
        foreach (var input in Inputs)
        {
            bounds = bounds.Unite(input?.FindBounds(source) ?? source);
        }

        return bounds.IsEmpty
            ? bounds
            : Extend(bounds);
    }

    // The same for the result of this filter alone
    protected virtual PaintRect Extend(PaintRect source)
    {
        return source;
    }

    protected static PaintRect AddBlur(PaintRect source, Vector2 deviation)
    {
        const float VisibleDistance = 3;
        var distance = deviation * VisibleDistance;
        return source.Expand(new EdgeWidths(distance.Y, distance.X, distance.Y, distance.X));
    }
}
