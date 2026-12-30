using System;

namespace HyperText.Layout.Geometry;

internal struct PhysicalOffset : IEquatable<PhysicalOffset>
{
    public LayoutUnit Left { get; set; }

    public LayoutUnit Top { get; set; }

    public PhysicalOffset(LayoutUnit left, LayoutUnit top)
    {
        Left = left;
        Top = top;
    }

    public readonly bool Equals(PhysicalOffset other)
    {
        return Left == other.Left && Top == other.Top;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is PhysicalOffset other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Left, Top);
    }

    public override readonly string ToString()
    {
        return $"{Left},{Top}";
    }

    public static PhysicalOffset operator +(PhysicalOffset left, PhysicalOffset right)
    {
        return new PhysicalOffset(left.Left + right.Left, left.Top + right.Top);
    }

    public static PhysicalOffset operator -(PhysicalOffset left, PhysicalOffset right)
    {
        return new PhysicalOffset(left.Left - right.Left, left.Top - right.Top);
    }

    public static bool operator ==(PhysicalOffset left, PhysicalOffset right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(PhysicalOffset left, PhysicalOffset right)
    {
        return !left.Equals(right);
    }
}
