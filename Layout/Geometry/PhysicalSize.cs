using System;

namespace HyperText.Layout.Geometry;

internal struct PhysicalSize : IEquatable<PhysicalSize>
{
    public LayoutUnit Width { get; set; }

    public LayoutUnit Height { get; set; }

    public readonly bool IsEmpty => Width.IsZero || Height.IsZero;

    public PhysicalSize(LayoutUnit width, LayoutUnit height)
    {
        Width = width;
        Height = height;
    }

    public readonly bool Equals(PhysicalSize other)
    {
        return Width == other.Width && Height == other.Height;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is PhysicalSize other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Width, Height);
    }

    public override readonly string ToString()
    {
        return $"{Width}x{Height}";
    }

    public static bool operator ==(PhysicalSize left, PhysicalSize right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(PhysicalSize left, PhysicalSize right)
    {
        return !left.Equals(right);
    }
}
