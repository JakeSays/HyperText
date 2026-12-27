using System.Numerics;
using SkiaSharp;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Display;

namespace Std.Html.Painting.Images;

// An image file that contains pixels. They are the same for every size.
internal sealed class BitmapFile : ImageFile
{
    private readonly BitmapImage _image;

    public BitmapFile(SKImage image)
    {
        _image = new BitmapImage(image);
    }

    // The pixels in the format PNG
    public byte[] Encode()
    {
        const int BestQuality = 100;
        using var data = _image.Image.Encode(SKEncodedImageFormat.Png, BestQuality);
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
