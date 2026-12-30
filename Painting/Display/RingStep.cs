using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// Fills the area between two shapes, such as a border.
internal sealed class RingStep : DrawingStep
{
    public RoundedRect Outer { get; }

    public RoundedRect Inner { get; }

    public PaintColor Color { get; }

    // The standard deviation of the blur for a shadow, or zero
    public float Blur { get; }

    public RingStep(RoundedRect outer, RoundedRect inner, PaintColor color, float blur = 0)
        : base(AddBlur(outer.Rect, blur))
    {
        Outer = outer;
        Inner = inner;
        Color = color;
        Blur = blur;
    }
}
