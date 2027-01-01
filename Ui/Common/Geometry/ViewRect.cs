using System;

namespace HyperText.Ui.Common.Geometry;

// An area in the units of the toolkit
internal readonly struct ViewRect : IEquatable<ViewRect>
{
    public double Left { get; }

    public double Top { get; }

    public double Width { get; }

    public double Height { get; }

    public double Right => Left + Width;

    public double Bottom => Top + Height;

    public ViewPoint TopLeft => new(Left, Top);

    public ViewPoint BottomLeft => new(Left, Bottom);

    public ViewPoint BottomRight => new(Right, Bottom);

    public ViewPoint Center => new(Left + (Width / 2), Top + (Height / 2));

    public ViewRect(double left, double top, double width, double height)
    {
        Left = left;
        Top = top;
        Width = width;
        Height = height;
    }

    public ViewRect(ViewSize size)
        : this(0, 0, size.Width, size.Height)
    {
    }

    public static bool operator ==(ViewRect left, ViewRect right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ViewRect left, ViewRect right)
    {
        return !left.Equals(right);
    }

    // All edges belong to the area.
    public bool Contains(ViewPoint point)
    {
        return point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;
    }

    public bool Contains(ViewRect other)
    {
        return Contains(other.TopLeft) && Contains(other.BottomRight);
    }

    // The result is empty if the areas do not have anything in common.
    public ViewRect Intersect(ViewRect other)
    {
        var left = Math.Max(Left, other.Left);
        var top = Math.Max(Top, other.Top);
        var right = Math.Min(Right, other.Right);
        var bottom = Math.Min(Bottom, other.Bottom);
        return right > left && bottom > top
            ? new ViewRect(left, top, right - left, bottom - top)
            : default;
    }

    public ViewRect Inflate(double margin)
    {
        return Inflate(margin, margin, margin, margin);
    }

    public ViewRect Inflate(double left, double top, double right, double bottom)
    {
        return new ViewRect(Left - left, Top - top, Math.Max(0, Width + left + right), Math.Max(0, Height + top + bottom));
    }

    public ViewRect Translate(ViewVector distance)
    {
        return new ViewRect(Left + distance.X, Top + distance.Y, Width, Height);
    }

    public ViewRect WithHeight(double height)
    {
        return new ViewRect(Left, Top, Width, height);
    }

    public bool Equals(ViewRect other)
    {
        return Left == other.Left && Top == other.Top && Width == other.Width && Height == other.Height;
    }

    public override bool Equals(object? obj)
    {
        return obj is ViewRect other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Left, Top, Width, Height);
    }
}
