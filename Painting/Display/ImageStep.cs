using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// Draws a part of an image.
internal sealed class ImageStep : DrawingStep
{
    public PaintImage Image { get; }

    // The part of the image, in its own pixels
    public PaintRect Source { get; }

    public PaintRect Destination { get; }

    // Whether enlarged pixels keep their sharp edges.
    public bool IsPixelated { get; }

    // Whether the pixels at the edges must not mix with those around the part.
    public bool IsSeparate { get; }

    public override DisplayList? InnerDrawing => Image.Drawing;

    public ImageStep(PaintImage image, PaintRect source, PaintRect destination, bool isPixelated, bool isSeparate = false)
        : base(destination)
    {
        Image = image;
        Source = source;
        Destination = destination;
        IsPixelated = isPixelated;
        IsSeparate = isSeparate;
    }
}
