namespace HyperText.Painting.Display;

// A color of a gradient, with its position between 0 and 1.
internal readonly struct GradientStop
{
    public float Position { get; }

    public PaintColor Color { get; }

    public GradientStop(float position, PaintColor color)
    {
        Position = position;
        Color = color;
    }
}
