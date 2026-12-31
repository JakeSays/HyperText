using System;

namespace HyperText.Dom.Geometry;

/// <summary>
/// A rectangle. The width and the height can be negative, and then the origin is not the corner at
/// the top left.
/// </summary>
public readonly struct DomRectangle : IEquatable<DomRectangle>
{
    /// <summary>The horizontal position of the origin.</summary>
    public double X { get; }

    /// <summary>The vertical position of the origin.</summary>
    public double Y { get; }

    /// <summary>The width from the origin.</summary>
    public double Width { get; }

    /// <summary>The height from the origin.</summary>
    public double Height { get; }

    /// <summary>The position of the left side.</summary>
    public double Left => Math.Min(X, X + Width);

    /// <summary>The position of the top side.</summary>
    public double Top => Math.Min(Y, Y + Height);

    /// <summary>The position of the right side.</summary>
    public double Right => Math.Max(X, X + Width);

    /// <summary>The position of the bottom side.</summary>
    public double Bottom => Math.Max(Y, Y + Height);

    /// <summary>Creates a rectangle.</summary>
    /// <param name="x">The horizontal position of the origin.</param>
    /// <param name="y">The vertical position of the origin.</param>
    /// <param name="width">The width from the origin.</param>
    /// <param name="height">The height from the origin.</param>
    public DomRectangle(double x, double y, double width, double height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    /// <summary>Checks whether two rectangles are equal.</summary>
    /// <param name="left">The first rectangle.</param>
    /// <param name="right">The second rectangle.</param>
    /// <returns>True if they have the same origin and size.</returns>
    public static bool operator ==(DomRectangle left, DomRectangle right)
    {
        return left.Equals(right);
    }

    /// <summary>Checks whether two rectangles are different.</summary>
    /// <param name="left">The first rectangle.</param>
    /// <param name="right">The second rectangle.</param>
    /// <returns>True if the origin or the size is different.</returns>
    public static bool operator !=(DomRectangle left, DomRectangle right)
    {
        return !left.Equals(right);
    }

    /// <summary>Compares the origin and the size.</summary>
    /// <param name="other">The rectangle to compare with.</param>
    /// <returns>True if they are equal.</returns>
    public bool Equals(DomRectangle other)
    {
        return X.Equals(other.X) && Y.Equals(other.Y) && Width.Equals(other.Width) && Height.Equals(other.Height);
    }

    /// <summary>Compares the origin and the size.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal rectangle.</returns>
    public override bool Equals(object? other)
    {
        return other is DomRectangle rectangle && Equals(rectangle);
    }

    /// <summary>Computes a hash code from the origin and the size.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(X, Y, Width, Height);
    }

    /// <summary>
    /// Returns the form of a <c>viewBox</c> attribute, for example <c>0 0 200 100</c>.
    /// </summary>
    /// <returns>The text.</returns>
    public override string ToString()
    {
        return $"{NumberRules.Format(X)} {NumberRules.Format(Y)} {NumberRules.Format(Width)} {NumberRules.Format(Height)}";
    }
}
