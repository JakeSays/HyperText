using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Adds an image, which does not depend on the layer.
internal sealed class BitmapFilter : PaintFilter
{
    public BitmapImage Image { get; }

    // The part of the image, in its own pixels
    public PaintRect Source { get; }

    public PaintRect Destination { get; }

    public BitmapFilter(BitmapImage image, PaintRect source, PaintRect destination)
        : base([], null, true)
    {
        Image = image;
        Source = source;
        Destination = destination;
    }
}
