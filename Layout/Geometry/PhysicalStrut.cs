using System;

namespace HyperText.Layout.Geometry;

// The width of something on the four sides of a box, such as its margins, borders or paddings.
internal struct PhysicalStrut : IEquatable<PhysicalStrut>
{
    public LayoutUnit Top { get; set; }

    public LayoutUnit Right { get; set; }

    public LayoutUnit Bottom { get; set; }

    public LayoutUnit Left { get; set; }

    public readonly LayoutUnit HorizontalSum => Left + Right;

    public readonly LayoutUnit VerticalSum => Top + Bottom;

    public readonly bool IsZero => Top.IsZero && Right.IsZero && Bottom.IsZero && Left.IsZero;

    public PhysicalStrut(LayoutUnit top, LayoutUnit right, LayoutUnit bottom, LayoutUnit left)
    {
        Top = top;
        Right = right;
        Bottom = bottom;
        Left = left;
    }

    public readonly bool Equals(PhysicalStrut other)
    {
        return Top == other.Top && Right == other.Right && Bottom == other.Bottom && Left == other.Left;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is PhysicalStrut other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Top, Right, Bottom, Left);
    }

    public override readonly string ToString()
    {
        return $"{Top} {Right} {Bottom} {Left}";
    }

    public static PhysicalStrut operator +(PhysicalStrut left, PhysicalStrut right)
    {
        return new PhysicalStrut(left.Top + right.Top, left.Right + right.Right, left.Bottom + right.Bottom, left.Left + right.Left);
    }

    public static bool operator ==(PhysicalStrut left, PhysicalStrut right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(PhysicalStrut left, PhysicalStrut right)
    {
        return !left.Equals(right);
    }
}
