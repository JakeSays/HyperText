using HyperText.Painting.Images;
using SkiaSharp;

namespace HyperText.Painting.Display;

// An image that consists of pixels
internal sealed class BitmapImage : PaintImage
{
    // All pixels of a still image, or the first frame of an animated one
    public SKImage FirstFrame { get; }

    // Chooses the frame, or null for a still image
    public FrameAnimation? Animation { get; }

    // The same image as a JPEG file that is not decoded yet, or null for other formats. A PDF file can contain it as it is, which needs less
    // room and keeps the quality.
    public SKImage? JpegFile { get; }

    public BitmapImage(SKImage firstFrame, FrameAnimation? animation, SKImage? jpegFile)
        : base(firstFrame.Width, firstFrame.Height)
    {
        FirstFrame = firstFrame;
        Animation = animation;
        JpegFile = jpegFile;
    }

    // The pixels for drawing. The caller has to dispose the result.
    public ImageFrame GetCurrentFrame()
    {
        return Animation is null
            ? new ImageFrame(FirstFrame, null)
            : Animation.GetCurrentFrame();
    }
}
