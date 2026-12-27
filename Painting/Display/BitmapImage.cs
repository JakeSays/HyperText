using SkiaSharp;

namespace Std.Html.Painting.Display;

// An image that consists of pixels
internal sealed class BitmapImage : PaintImage
{
    public SKImage Image { get; }

    public BitmapImage(SKImage image)
        : base(image.Width, image.Height)
    {
        Image = image;
    }
}
