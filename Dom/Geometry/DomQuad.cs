using System;

namespace HyperText.Dom.Geometry;

/// <summary>A shape with four corners, for example a rectangle after a rotation.</summary>
public readonly struct DomQuad : IEquatable<DomQuad>
{
    /// <summary>The first corner. For a rectangle, this is the origin.</summary>
    public DomPoint Point1 { get; }

    /// <summary>The second corner. For a rectangle, this is the end of the top side.</summary>
    public DomPoint Point2 { get; }

    /// <summary>The third corner, which is opposite of the first one.</summary>
    public DomPoint Point3 { get; }

    /// <summary>The fourth corner.</summary>
    public DomPoint Point4 { get; }

    /// <summary>Creates a shape with four corners.</summary>
    /// <param name="point1">The first corner.</param>
    /// <param name="point2">The second corner.</param>
    /// <param name="point3">The third corner.</param>
    /// <param name="point4">The fourth corner.</param>
    public DomQuad(DomPoint point1, DomPoint point2, DomPoint point3, DomPoint point4)
    {
        Point1 = point1;
        Point2 = point2;
        Point3 = point3;
        Point4 = point4;
    }

    /// <summary>Creates the shape of a rectangle.</summary>
    /// <param name="rectangle">The rectangle.</param>
    public DomQuad(DomRectangle rectangle)
    {
        var right = rectangle.X + rectangle.Width;
        var bottom = rectangle.Y + rectangle.Height;
        Point1 = new(rectangle.X, rectangle.Y);
        Point2 = new(right, rectangle.Y);
        Point3 = new(right, bottom);
        Point4 = new(rectangle.X, bottom);
    }

    /// <summary>Checks whether two shapes are equal.</summary>
    /// <param name="left">The first shape.</param>
    /// <param name="right">The second shape.</param>
    /// <returns>True if all corners are equal.</returns>
    public static bool operator ==(DomQuad left, DomQuad right)
    {
        return left.Equals(right);
    }

    /// <summary>Checks whether two shapes are different.</summary>
    /// <param name="left">The first shape.</param>
    /// <param name="right">The second shape.</param>
    /// <returns>True if any corner is different.</returns>
    public static bool operator !=(DomQuad left, DomQuad right)
    {
        return !left.Equals(right);
    }

    /// <summary>Calculates the smallest rectangle that contains all corners.</summary>
    /// <returns>The rectangle.</returns>
    public DomRectangle GetBounds()
    {
        var left = Math.Min(Math.Min(Point1.X, Point2.X), Math.Min(Point3.X, Point4.X));
        var top = Math.Min(Math.Min(Point1.Y, Point2.Y), Math.Min(Point3.Y, Point4.Y));
        var right = Math.Max(Math.Max(Point1.X, Point2.X), Math.Max(Point3.X, Point4.X));
        var bottom = Math.Max(Math.Max(Point1.Y, Point2.Y), Math.Max(Point3.Y, Point4.Y));
        return new DomRectangle(left, top, right - left, bottom - top);
    }

    /// <summary>Compares all corners.</summary>
    /// <param name="other">The shape to compare with.</param>
    /// <returns>True if they are equal.</returns>
    public bool Equals(DomQuad other)
    {
        return Point1 == other.Point1 && Point2 == other.Point2 && Point3 == other.Point3 && Point4 == other.Point4;
    }

    /// <summary>Compares all corners.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal shape.</returns>
    public override bool Equals(object? other)
    {
        return other is DomQuad quad && Equals(quad);
    }

    /// <summary>Computes a hash code from all corners.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Point1, Point2, Point3, Point4);
    }

    /// <summary>Returns the corners, for example <c>0 0, 10 0, 10 5, 0 5</c>.</summary>
    /// <returns>The text.</returns>
    public override string ToString()
    {
        return $"{Point1}, {Point2}, {Point3}, {Point4}";
    }
}
