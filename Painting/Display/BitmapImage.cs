using SkiaSharp;
using Std.Html.Painting.Images;

namespace Std.Html.Painting.Display;

// An image that consists of pixels
internal sealed class BitmapImage : PaintImage
{
    // All pixels of a still image, or the first frame of an animated one
    public SKImage FirstFrame { get; }

    // Chooses the frame, or null for a still image
    public ImageAnimation? Animation { get; }

    public BitmapImage(SKImage firstFrame, ImageAnimation? animation)
        : base(firstFrame.Width, firstFrame.Height)
    {
        FirstFrame = firstFrame;
        Animation = animation;
    }

    // The pixels for drawing. The caller has to dispose the result.
    public ImageFrame GetCurrentFrame()
    {
        return Animation is null
            ? new ImageFrame(FirstFrame, null)
            : Animation.GetCurrentFrame();
    }
}
