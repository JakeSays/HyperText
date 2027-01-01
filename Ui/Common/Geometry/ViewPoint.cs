using System;

namespace HyperText.Ui.Common.Geometry;

// A place in the units of the toolkit. The points of .NET itself have the type "float", which is
// not exact enough far down in a long document.
internal readonly struct ViewPoint : IEquatable<ViewPoint>
{
    public double X { get; }

    public double Y { get; }

    public ViewPoint(double x, double y)
    {
        X = x;
        Y = y;
    }

    public static bool operator ==(ViewPoint left, ViewPoint right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ViewPoint left, ViewPoint right)
    {
        return !left.Equals(right);
    }

    public static ViewPoint operator +(ViewPoint point, ViewVector distance)
    {
        return new ViewPoint(point.X + distance.X, point.Y + distance.Y);
    }

    public static ViewPoint operator -(ViewPoint point, ViewVector distance)
    {
        return new ViewPoint(point.X - distance.X, point.Y - distance.Y);
    }

    public static ViewVector operator -(ViewPoint end, ViewPoint start)
    {
        return new ViewVector(end.X - start.X, end.Y - start.Y);
    }

    public bool Equals(ViewPoint other)
    {
        return X == other.X && Y == other.Y;
    }

    public override bool Equals(object? obj)
    {
        return obj is ViewPoint other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(X, Y);
    }
}
