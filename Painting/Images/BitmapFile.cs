using System.Numerics;
using SkiaSharp;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Display;

namespace Std.Html.Painting.Images;

// An image file that contains pixels. They are the same for every size.
internal sealed class BitmapFile : ImageFile
{
    private readonly BitmapImage _image;

    // Chooses the frame of an animated image, or null for a still one
    public ImageAnimation? Animation => _image.Animation;

    public BitmapFile(SKImage firstFrame, ImageAnimation? animation = null)
    {
        _image = new BitmapImage(firstFrame, animation);
    }

    // The pixels in the format PNG
    public byte[] Encode()
    {
        const int BestQuality = 100;
        using var data = _image.FirstFrame.Encode(SKEncodedImageFormat.Png, BestQuality);
        return data.ToArray();
    }

    public override ReplacedContent CreateContent(float density)
    {
        return new ReplacedContent(_image.Width / density, _image.Height / density, null, null, this);
    }

    public override PaintImage? GetImage(Vector2 size, float zoom, bool isDark)
    {
        return _image;
    }
}
