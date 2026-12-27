namespace Std.Html.Painting.Display;

// An image that consists of drawing steps, such as an SVG file
internal sealed class DrawnImage : PaintImage
{
    public override DisplayList Drawing { get; }

    public DrawnImage(DisplayList drawing, float width, float height)
        : base(width, height)
    {
        Drawing = drawing;
    }
}
