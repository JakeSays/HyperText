using HyperText.Layout.Geometry;

namespace HyperText.Layout.Floats;

// The part of a line that a shape covers
internal readonly struct ShapeInterval
{
    public LayoutUnit Left { get; }

    public LayoutUnit Right { get; }

    public ShapeInterval(LayoutUnit left, LayoutUnit right)
    {
        Left = left;
        Right = right;
    }

    public ShapeInterval(float left, float right)
        : this(LayoutUnit.FromPixels(left), LayoutUnit.FromPixels(right))
    {
    }
}
