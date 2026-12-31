using System;
using System.Drawing;
using System.Globalization;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Placements;

/// <summary>
/// The radii of the round corners of a box, in CSS pixels. Each corner is a quarter of an ellipse
/// with a horizontal and a vertical radius. A sharp corner has a size of zero.
/// </summary>
public readonly struct BoxCorners : IEquatable<BoxCorners>
{
    /// <summary>The radii of the corner at the top left.</summary>
    public SizeF TopLeft { get; }

    /// <summary>The radii of the corner at the top right.</summary>
    public SizeF TopRight { get; }

    /// <summary>The radii of the corner at the bottom right.</summary>
    public SizeF BottomRight { get; }

    /// <summary>The radii of the corner at the bottom left.</summary>
    public SizeF BottomLeft { get; }

    /// <summary>Whether all corners are sharp.</summary>
    public bool IsZero => TopLeft.IsEmpty && TopRight.IsEmpty && BottomRight.IsEmpty && BottomLeft.IsEmpty;

    /// <summary>Creates the radii.</summary>
    /// <param name="topLeft">The radii of the corner at the top left.</param>
    /// <param name="topRight">The radii of the corner at the top right.</param>
    /// <param name="bottomRight">The radii of the corner at the bottom right.</param>
    /// <param name="bottomLeft">The radii of the corner at the bottom left.</param>
    public BoxCorners(SizeF topLeft, SizeF topRight, SizeF bottomRight, SizeF bottomLeft)
    {
        TopLeft = topLeft;
        TopRight = topRight;
        BottomRight = bottomRight;
        BottomLeft = bottomLeft;
    }

    internal BoxCorners(CornerRadii radii, float scale)
        : this(Scale(radii.TopLeft, scale), Scale(radii.TopRight, scale), Scale(radii.BottomRight, scale), Scale(radii.BottomLeft, scale))
    {
    }

    /// <summary>Compares the radii with those of another object.</summary>
    /// <param name="other">The other object.</param>
    /// <returns>Whether all radii are equal.</returns>
    public bool Equals(BoxCorners other)
    {
        return TopLeft == other.TopLeft && TopRight == other.TopRight && BottomRight == other.BottomRight && BottomLeft == other.BottomLeft;
    }

    /// <summary>Compares the radii with those of another object.</summary>
    /// <param name="obj">The other object.</param>
    /// <returns>Whether the other object has the same type and equal radii.</returns>
    public override bool Equals(object? obj)
    {
        return obj is BoxCorners other && Equals(other);
    }

    /// <summary>Calculates a number for hash tables.</summary>
    /// <returns>The number, which is the same for equal radii.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(TopLeft, TopRight, BottomRight, BottomLeft);
    }

    /// <summary>
    /// Returns the radii of the four corners, from the top left in the direction of a clock.
    /// </summary>
    /// <returns>The horizontal and the vertical radius of each corner.</returns>
    public override string ToString()
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{TopLeft.Width}/{TopLeft.Height} {TopRight.Width}/{TopRight.Height} {BottomRight.Width}/{BottomRight.Height} {BottomLeft.Width}/{BottomLeft.Height}");
    }

    /// <summary>Compares two objects.</summary>
    /// <param name="left">The first object.</param>
    /// <param name="right">The second object.</param>
    /// <returns>Whether all radii are equal.</returns>
    public static bool operator ==(BoxCorners left, BoxCorners right)
    {
        return left.Equals(right);
    }

    /// <summary>Compares two objects.</summary>
    /// <param name="left">The first object.</param>
    /// <param name="right">The second object.</param>
    /// <returns>Whether at least one of the radii differs.</returns>
    public static bool operator !=(BoxCorners left, BoxCorners right)
    {
        return !left.Equals(right);
    }

    private static SizeF Scale(Vector2 radius, float scale)
    {
        return new SizeF(radius * scale);
    }
}
