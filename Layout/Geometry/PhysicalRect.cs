using System;

namespace HyperText.Layout.Geometry;

internal struct PhysicalRect : IEquatable<PhysicalRect>
{
    public PhysicalOffset Offset { get; set; }

    public PhysicalSize Size { get; set; }

    public readonly LayoutUnit Left => Offset.Left;

    public readonly LayoutUnit Top => Offset.Top;

    public readonly LayoutUnit Right => Offset.Left + Size.Width;

    public readonly LayoutUnit Bottom => Offset.Top + Size.Height;

    public readonly bool IsEmpty => Size.IsEmpty;

    public PhysicalRect(PhysicalOffset offset, PhysicalSize size)
    {
        Offset = offset;
        Size = size;
    }

    public readonly bool Contains(PhysicalOffset point)
    {
        return point.Left >= Left && point.Left < Right && point.Top >= Top && point.Top < Bottom;
    }

    public readonly bool Intersects(PhysicalRect other)
    {
        return !IsEmpty && !other.IsEmpty && Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
    }

    public readonly PhysicalRect Move(PhysicalOffset distance)
    {
        return new PhysicalRect(Offset + distance, Size);
    }

    // The smallest area with both. An empty area does not count.
    public readonly PhysicalRect Unite(PhysicalRect other)
    {
        if (other.IsEmpty)
        {
            return this;
        }

        return IsEmpty
            ? other
            : UniteEvenIfEmpty(other);
    }

    public readonly PhysicalRect UniteEvenIfEmpty(PhysicalRect other)
    {
        var left = LayoutUnit.Min(Left, other.Left);
        var top = LayoutUnit.Min(Top, other.Top);
        var right = LayoutUnit.Max(Right, other.Right);
        var bottom = LayoutUnit.Max(Bottom, other.Bottom);
        return new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(right - left, bottom - top));
    }

    public readonly PhysicalRect Expand(PhysicalStrut outsets)
    {
        return new PhysicalRect(
            new PhysicalOffset(Left - outsets.Left, Top - outsets.Top),
            new PhysicalSize(Size.Width + outsets.HorizontalSum, Size.Height + outsets.VerticalSum));
    }

    public readonly PhysicalRect Shrink(PhysicalStrut insets)
    {
        return new PhysicalRect(
            new PhysicalOffset(Left + insets.Left, Top + insets.Top),
            new PhysicalSize(
                (Size.Width - insets.HorizontalSum).ClampNegativeToZero(),
                (Size.Height - insets.VerticalSum).ClampNegativeToZero()));
    }

    public readonly bool Equals(PhysicalRect other)
    {
        return Offset == other.Offset && Size == other.Size;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is PhysicalRect other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Offset, Size);
    }

    public override readonly string ToString()
    {
        return $"{Offset} {Size}";
    }

    public static bool operator ==(PhysicalRect left, PhysicalRect right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(PhysicalRect left, PhysicalRect right)
    {
        return !left.Equals(right);
    }
}
