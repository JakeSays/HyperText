using System.Collections.Immutable;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Filters;

// A calculation with the pixels of a layer. The inputs are the results of other filters. All lengths are in the coordinates in
// which the layer starts.
internal abstract class PaintFilter
{
    // Far beyond every limit, but small enough that no sum of two weights is too large for its type
    private const long MaximumWeight = long.MaxValue / 2;

    // Several filters can share an input. The value null stands for the pixels of the layer itself.
    public ImmutableArray<PaintFilter?> Inputs { get; }

    // The area of the result, or null if it does not have a limit.
    public PaintRect? Area { get; }

    // How often filters are used in total. A short chain is enough for billions, if each filter uses the one before it twice.
    public long Weight { get; }

    // The longest way from this filter to the layer
    public int Depth { get; }

    // Whether the result can be visible even if the layer is empty.
    public bool HasOwnContent { get; }

    protected PaintFilter(ImmutableArray<PaintFilter?> inputs, PaintRect? area, bool hasOwnContent = false, long weight = 1)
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
                HasOwnContent |= input.HasOwnContent;
            }
        }
    }
}
