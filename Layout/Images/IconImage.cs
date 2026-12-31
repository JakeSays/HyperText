using HyperText.Layout.Boxes;

namespace HyperText.Layout.Images;

// The small picture for an image that is not available. The application draws a picture of its own.
internal sealed class IconImage : ContentImage
{
    // The size of the pictures in browsers, in CSS pixels
    private const float Size = 16;

    public static readonly IconImage Broken = new(false);

    public static readonly IconImage Placeholder = new(true);

    // Whether the application could still download the image.
    public bool IsPlaceholder { get; }

    private IconImage(bool isPlaceholder)
    {
        IsPlaceholder = isPlaceholder;
    }

    public override ReplacedContent CreateContent(float density)
    {
        return new ReplacedContent(Size / density, Size / density, null, null, this);
    }
}
