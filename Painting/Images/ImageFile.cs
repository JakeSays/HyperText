using System.Numerics;
using HyperText.Layout.Images;
using HyperText.Painting.Display;

namespace HyperText.Painting.Images;

// A file with an image, which can appear in several places and sizes.
internal abstract class ImageFile : ContentImage
{
    // Moves the image, or null if it always looks the same
    public virtual ImageAnimation? Animation => null;

    // The image for a place with this size on the screen. The zoom is the number of pixels on the
    // screen for each CSS pixel. The result is null if nothing is visible.
    public abstract PaintImage? GetImage(Vector2 size, float zoom, bool isDark);
}
