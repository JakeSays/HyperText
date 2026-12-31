using System.Collections.Immutable;

namespace HyperText.Painting.Display;

// Everything that is visible of a document, in the order of drawing. Building it once keeps the
// order in one place.
internal sealed class DisplayList
{
    public static readonly DisplayList Empty = new([], 0, 0);

    public ImmutableArray<PaintStep> Steps { get; }

    // How many shapes the painter has to draw, including those of the images in the list.
    public long ShapeCount { get; }

    // How many images are inside each other. The value is zero if the list does not contain any
    // drawing.
    public int Depth { get; }

    public DisplayList(ImmutableArray<PaintStep> steps, long shapeCount, int depth)
    {
        Steps = steps;
        ShapeCount = shapeCount;
        Depth = depth;
    }
}
