using HyperText.Layout.Geometry;

namespace HyperText.Painting.Recoloring;

// An area that a page has filled with a color or an image
internal sealed class BackdropArea
{
    public PaintRect Rect { get; }

    public Backdrop Backdrop { get; }

    // The place in the order of drawing
    public int Index { get; }

    public BackdropArea(PaintRect rect, Backdrop backdrop, int index)
    {
        Rect = rect;
        Backdrop = backdrop;
        Index = index;
    }
}
