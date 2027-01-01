using System;

namespace HyperText.Ui.Common.Geometry;

// A size in the units of the toolkit
internal readonly struct ViewSize : IEquatable<ViewSize>
{
    public double Width { get; }

    public double Height { get; }

    public ViewSize(double width, double height)
    {
        Width = width;
        Height = height;
    }

    public static bool operator ==(ViewSize left, ViewSize right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ViewSize left, ViewSize right)
    {
        return !left.Equals(right);
    }

    public bool Equals(ViewSize other)
    {
        return Width == other.Width && Height == other.Height;
    }

    public override bool Equals(object? obj)
    {
        return obj is ViewSize other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Width, Height);
    }
}
