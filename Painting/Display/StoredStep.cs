using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Display;

// Draws a list that an earlier page may have drawn at another place. The painter can leave out the
// whole list if it is outside the window.
internal sealed class StoredStep : PaintStep
{
    public DisplayList List { get; }

    // The distance from the original place in whole pixels
    public Vector2 Translation { get; }

    // The area at the new place
    public PaintRect Bounds { get; }

    public StoredStep(DisplayList list, Vector2 translation, PaintRect bounds)
    {
        List = list;
        Translation = translation;
        Bounds = bounds;
    }
}
