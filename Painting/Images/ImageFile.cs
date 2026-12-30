using System.Numerics;
using HyperText.Layout.Boxes;
using HyperText.Painting.Display;

namespace HyperText.Painting.Images;

// A file with an image, which can appear in several places and sizes.
internal abstract class ImageFile
{
    // Moves the image, or null if it always looks the same
    public virtual ImageAnimation? Animation => null;

    // The natural size for the layout. The density is the number of pixels of the image for each CSS pixel.
    public abstract ReplacedContent CreateContent(float density);

    // The image for a place with this size on the screen. The zoom is the number of pixels on the screen for each CSS pixel. The
    // result is null if nothing is visible.
    public abstract PaintImage? GetImage(Vector2 size, float zoom, bool isDark);
}
