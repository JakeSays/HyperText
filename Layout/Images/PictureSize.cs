using System.Drawing;

namespace HyperText.Layout.Images;

// The size of a picture in pixels
internal readonly struct PictureSize
{
    // The size of the upright picture
    public Size Size { get; }

    // How the pixels in the file have to be turned or mirrored
    public PixelOrigin Origin { get; }

    // The size of the pixels as they are in the file
    public Size OriginalSize => PictureDirection.SwapsSides(Origin)
        ? new Size(Size.Height, Size.Width)
        : Size;

    private PictureSize(Size size, PixelOrigin origin)
    {
        Size = size;
        Origin = origin;
    }

    public static PictureSize CreateUpright(Size size, PixelOrigin origin = PixelOrigin.TopLeft)
    {
        return new PictureSize(size, origin);
    }

    // The width and the height are those of the pixels in the file.
    public static PictureSize CreateFromFile(int width, int height, PixelOrigin origin = PixelOrigin.TopLeft)
    {
        var size = PictureDirection.SwapsSides(origin)
            ? new Size(height, width)
            : new Size(width, height);
        return new PictureSize(size, origin);
    }
}
