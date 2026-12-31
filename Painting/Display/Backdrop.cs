using HyperText.Layout.Geometry;
using HyperText.Painting.Filters;

namespace HyperText.Painting.Display;

// A layer that starts with a copy of everything below it. The copy has gone through a filter, and
// only a part of it is visible.
internal sealed class Backdrop
{
    public PaintFilter Filter { get; }

    public RoundedRect Shape { get; }

    // Both are in the coordinates in which the layer starts.
    public Backdrop(PaintFilter filter, RoundedRect shape)
    {
        Filter = filter;
        Shape = shape;
    }
}
