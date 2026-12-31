using HyperText.Css.Colors;

namespace HyperText.Layout.Gradients;

// A color of a gradient, with its position between 0 and 1.
internal readonly struct GradientColor
{
    public float Position { get; }

    public CssColor Color { get; }

    public GradientColor(float position, CssColor color)
    {
        Position = position;
        Color = color;
    }
}
