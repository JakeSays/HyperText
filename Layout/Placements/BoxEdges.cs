using System;
using System.Globalization;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Placements;

/// <summary>
/// A width for each side of a box, for example that of its border, in CSS pixels.
/// </summary>
public readonly struct BoxEdges : IEquatable<BoxEdges>
{
    /// <summary>The width at the top.</summary>
    public float Top { get; }

    /// <summary>The width on the right.</summary>
    public float Right { get; }

    /// <summary>The width at the bottom.</summary>
    public float Bottom { get; }

    /// <summary>The width on the left.</summary>
    public float Left { get; }

    /// <summary>Whether all of the widths are zero.</summary>
    public bool IsZero => Top == 0 && Right == 0 && Bottom == 0 && Left == 0;

    /// <summary>Creates the widths.</summary>
    /// <param name="top">The width at the top.</param>
    /// <param name="right">The width on the right.</param>
    /// <param name="bottom">The width at the bottom.</param>
    /// <param name="left">The width on the left.</param>
    public BoxEdges(float top, float right, float bottom, float left)
    {
        Top = top;
        Right = right;
        Bottom = bottom;
        Left = left;
    }

    internal BoxEdges(PhysicalStrut widths, float scale)
        : this(widths.Top.ToSingle() * scale, widths.Right.ToSingle() * scale, widths.Bottom.ToSingle() * scale, widths.Left.ToSingle() * scale)
    {
    }

    /// <summary>Compares the widths with those of another object.</summary>
    /// <param name="other">The other object.</param>
    /// <returns>Whether all widths are equal.</returns>
    public bool Equals(BoxEdges other)
    {
        return Top == other.Top && Right == other.Right && Bottom == other.Bottom && Left == other.Left;
    }

    /// <summary>Compares the widths with those of another object.</summary>
    /// <param name="obj">The other object.</param>
    /// <returns>Whether the other object has the same type and equal widths.</returns>
    public override bool Equals(object? obj)
    {
        return obj is BoxEdges other && Equals(other);
    }

    /// <summary>Calculates a number for hash tables.</summary>
    /// <returns>The number, which is the same for equal widths.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Top, Right, Bottom, Left);
    }

    /// <summary>Returns the four widths in the order of CSS.</summary>
    /// <returns>The widths at the top, on the right, at the bottom and on the left.</returns>
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Top} {Right} {Bottom} {Left}");
    }

    /// <summary>Compares two objects.</summary>
    /// <param name="left">The first object.</param>
    /// <param name="right">The second object.</param>
    /// <returns>Whether all widths are equal.</returns>
    public static bool operator ==(BoxEdges left, BoxEdges right)
    {
        return left.Equals(right);
    }

    /// <summary>Compares two objects.</summary>
    /// <param name="left">The first object.</param>
    /// <param name="right">The second object.</param>
    /// <returns>Whether at least one of the widths differs.</returns>
    public static bool operator !=(BoxEdges left, BoxEdges right)
    {
        return !left.Equals(right);
    }
}
