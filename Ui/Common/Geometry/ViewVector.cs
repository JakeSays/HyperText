using System;

namespace HyperText.Ui.Common.Geometry;

// A distance in the units of the toolkit
internal readonly struct ViewVector : IEquatable<ViewVector>
{
    public double X { get; }

    public double Y { get; }

    public ViewVector(double x, double y)
    {
        X = x;
        Y = y;
    }

    public static bool operator ==(ViewVector left, ViewVector right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ViewVector left, ViewVector right)
    {
        return !left.Equals(right);
    }

    public static ViewVector operator +(ViewVector left, ViewVector right)
    {
        return new ViewVector(left.X + right.X, left.Y + right.Y);
    }

    public static ViewVector operator -(ViewVector left, ViewVector right)
    {
        return new ViewVector(left.X - right.X, left.Y - right.Y);
    }

    public static ViewVector operator *(ViewVector distance, double factor)
    {
        return new ViewVector(distance.X * factor, distance.Y * factor);
    }

    public ViewVector WithX(double x)
    {
        return new ViewVector(x, Y);
    }

    public ViewVector WithY(double y)
    {
        return new ViewVector(X, y);
    }

    public bool Equals(ViewVector other)
    {
        return X == other.X && Y == other.Y;
    }

    public override bool Equals(object? obj)
    {
        return obj is ViewVector other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(X, Y);
    }
}
