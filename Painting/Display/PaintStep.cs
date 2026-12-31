namespace HyperText.Painting.Display;

// A step of the display list. Steps never change, because another thread draws them.
internal abstract class PaintStep
{
    // The steps of an image or a pattern that this step displays, or null. These can contain
    // further drawings.
    public virtual DisplayList? InnerDrawing => null;
}
