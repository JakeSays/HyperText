using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Filters;

// Repeats a part of the input in both directions.
internal sealed class TileFilter : PaintFilter
{
    // The part that repeats
    public PaintRect Source { get; }

    public PaintRect Destination { get; }

    public TileFilter(PaintFilter input, PaintRect source, PaintRect destination)
        : base([input], null)
    {
        Source = source;
        Destination = destination;
    }
}
