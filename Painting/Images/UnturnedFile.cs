using System.Numerics;
using SkiaSharp;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Pages;

namespace Std.Html.Painting.Images;

// The pixels of an image as they are in the file, for the property "image-orientation". Otherwise a picture always is upright.
internal sealed class UnturnedFile : ImageFile
{
    private readonly BitmapImage _image;
    private readonly SKEncodedOrigin _origin;
    private readonly Vector2 _size;

    public override FrameAnimation? Animation => _image.Animation;

    // The image is the upright one.
    public UnturnedFile(BitmapImage image, SKEncodedOrigin origin)
    {
        _image = image;
        _origin = origin;
        _size = PictureDirection.SwapsSides(origin)
            ? new Vector2(image.Height, image.Width)
            : new Vector2(image.Width, image.Height);
    }

    public override ReplacedContent CreateContent(float density)
    {
        return new ReplacedContent(_size.X / density, _size.Y / density, null, null, this);
    }

    public override PaintImage? GetImage(Vector2 size, float zoom, bool isDark)
    {
        Matrix3x2.Invert(PictureDirection.GetMatrix(_origin, _size.X, _size.Y), out var matrix);
        var area = PaintRect.FromSize(0, 0, _image.Width, _image.Height);
        var list = new DisplayListBuilder(RenderingLimits.Default);
        list.Save();
        list.Transform(matrix);
        list.Add(new ImageStep(_image, area, area, false));
        list.Restore();
        return new DrawnImage(list.Build(), _size.X, _size.Y);
    }
}
