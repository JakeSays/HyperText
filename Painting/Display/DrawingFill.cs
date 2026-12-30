using System.Numerics;

namespace HyperText.Painting.Display;

// A drawing that repeats in both directions. The first repetition starts at the origin.
internal sealed class DrawingFill : PaintFill
{
    public override DisplayList Drawing { get; }

    // The size of a repetition. Everything outside of it is cut off.
    public Vector2 Size { get; }

    public DrawingFill(DisplayList drawing, Vector2 size)
    {
        Drawing = drawing;
        Size = size;
    }
}
