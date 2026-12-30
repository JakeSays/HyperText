using HyperText.Painting.Images;

namespace HyperText.Painting.Display;

// An image that consists of drawing steps, such as an SVG file
internal sealed class DrawnImage : PaintImage
{
    // Replaces the steps while the image moves, or null for a still image
    private readonly AnimatedDrawing? _animation;

    // The steps at the time of the layout
    public override DisplayList Drawing { get; }

    public DrawnImage(DisplayList drawing, float width, float height, AnimatedDrawing? animation = null)
        : base(width, height)
    {
        Drawing = drawing;
        _animation = animation;
    }

    // The steps for the screen
    public DisplayList GetCurrentDrawing()
    {
        return _animation?.GetCurrentSteps() ?? Drawing;
    }
}
