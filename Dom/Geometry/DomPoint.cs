using System;

namespace HyperText.Dom.Geometry;

/// <summary>A place in a plane or in space.</summary>
public readonly struct DomPoint : IEquatable<DomPoint>
{
    // Null stands for 1, so that the default value of the structure is a normal point too.
    private readonly double? _perspective;

    /// <summary>The distance from the left side.</summary>
    public double X { get; }

    /// <summary>The distance from the top.</summary>
    public double Y { get; }

    /// <summary>The distance in front of the plane.</summary>
    public double Z { get; }

    /// <summary>The perspective, which is 1 for an ordinary point.</summary>
    public double W => _perspective ?? 1;

    /// <summary>Creates a point.</summary>
    /// <param name="x">The distance from the left side.</param>
    /// <param name="y">The distance from the top.</param>
    /// <param name="z">The distance in front of the plane.</param>
    /// <param name="w">The perspective, which is 1 for an ordinary point.</param>
    public DomPoint(double x, double y, double z = 0, double w = 1)
    {
        X = x;
        Y = y;
        Z = z;
        _perspective = w;
    }

    /// <summary>Checks whether two points are equal.</summary>
    /// <param name="left">The first point.</param>
    /// <param name="right">The second point.</param>
    /// <returns>True if all four values are equal.</returns>
    public static bool operator ==(DomPoint left, DomPoint right)
    {
        return left.Equals(right);
    }

    /// <summary>Checks whether two points are different.</summary>
    /// <param name="left">The first point.</param>
    /// <param name="right">The second point.</param>
    /// <returns>True if any of the four values is different.</returns>
    public static bool operator !=(DomPoint left, DomPoint right)
    {
        return !left.Equals(right);
    }

    /// <summary>Calculates where a transformation moves the point.</summary>
    /// <param name="matrix">The transformation.</param>
    /// <returns>The new point.</returns>
    public DomPoint Transform(DomMatrix matrix)
    {
        return matrix.TransformPoint(this);
    }

    /// <summary>Compares all four values.</summary>
    /// <param name="other">The point to compare with.</param>
    /// <returns>True if they are equal.</returns>
    public bool Equals(DomPoint other)
    {
        return X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z) && W.Equals(other.W);
    }

    /// <summary>Compares all four values.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal point.</returns>
    public override bool Equals(object? other)
    {
        return other is DomPoint point && Equals(point);
    }

    /// <summary>Computes a hash code from all four values.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(X, Y, Z, W);
    }

    /// <summary>Returns the first two values, for example <c>10 20</c>.</summary>
    /// <returns>The text.</returns>
    public override string ToString()
    {
        return $"{NumberRules.Format(X)} {NumberRules.Format(Y)}";
    }
}
