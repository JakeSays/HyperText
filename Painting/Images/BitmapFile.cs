using System.Numerics;
using HyperText.Layout.Boxes;
using HyperText.Painting.Display;
using SkiaSharp;

namespace HyperText.Painting.Images;

// An image file that contains pixels. They are the same for every size.
internal sealed class BitmapFile : ImageFile
{
    private readonly BitmapImage _image;

    // Where the first row and the first column of the pixels in the file belong. The image already is upright.
    private readonly SKEncodedOrigin _origin;

    public override FrameAnimation? Animation => _image.Animation;

    public BitmapFile(
        SKImage firstFrame,
        FrameAnimation? animation = null,
        SKImage? jpegFile = null,
        SKEncodedOrigin origin = SKEncodedOrigin.TopLeft)
    {
        _image = new BitmapImage(firstFrame, animation, jpegFile);
        _origin = origin;
    }

    // The same image with its first frame only
    public BitmapFile WithoutAnimation()
    {
        return Animation is null
            ? this
            : new BitmapFile(_image.FirstFrame, origin: _origin);
    }

    // The same image with the direction that the pixels have in the file
    public ImageFile WithoutTurn()
    {
        return _origin is SKEncodedOrigin.TopLeft
            ? this
            : new UnturnedFile(_image, _origin);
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
