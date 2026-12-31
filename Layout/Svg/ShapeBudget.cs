namespace HyperText.Layout.Svg;

// How much more the SVG images of a page can draw. Everything after that is missing, because a
// small file could otherwise contain billions of copies.
internal sealed class ShapeBudget
{
    // How many more elements can become visible
    public int NodeCount { get; set; }

    // The same for the drawing. Symbols and masks draw their elements again at every place.
    public int DrawingCount { get; set; }

    public ShapeBudget(int maximumShapeCount)
    {
        NodeCount = maximumShapeCount;
        DrawingCount = maximumShapeCount;
    }
}
