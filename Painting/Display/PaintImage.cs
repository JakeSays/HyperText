namespace HyperText.Painting.Display;

// An image that is ready for the screen
internal abstract class PaintImage
{
    public float Width { get; }

    public float Height { get; }

    // The steps of the image, or null if it consists of pixels.
    public virtual DisplayList? Drawing => null;

    protected PaintImage(float width, float height)
    {
        Width = width;
        Height = height;
    }
}
