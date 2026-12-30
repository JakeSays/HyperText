namespace HyperText.Painting.Display;

internal sealed class SolidFill : PaintFill
{
    public PaintColor Color { get; }

    public SolidFill(PaintColor color)
    {
        Color = color;
    }
}
