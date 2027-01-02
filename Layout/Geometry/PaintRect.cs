using System;
using System.Globalization;
using System.Numerics;

namespace HyperText.Layout.Geometry;

// An area in device pixels. The edges can be between two pixels.
internal readonly struct PaintRect : IEquatable<PaintRect>
{
    public static readonly PaintRect Everything = new(float.MinValue, float.MinValue, float.MaxValue, float.MaxValue);

    public float Left { get; }

    public float Top { get; }

    public float Right { get; }

    public float Bottom { get; }

    public float Width => Right - Left;

    public float Height => Bottom - Top;

    public Vector2 Size => new(Width, Height);

    public bool IsEmpty => !(Right > Left && Bottom > Top);

    public Vector2 TopLeft => new(Left, Top);

    public Vector2 TopRight => new(Right, Top);

    public Vector2 BottomRight => new(Right, Bottom);

    public Vector2 BottomLeft => new(Left, Bottom);

    public Vector2 Center => new((Left + Right) / 2, (Top + Bottom) / 2);

    public PaintRect(float left, float top, float right, float bottom)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }

    public static PaintRect FromSize(float left, float top, float width, float height)
    {
        return new PaintRect(left, top, left + width, top + height);
    }

    public static PaintRect FromExactRect(PhysicalRect rect)
    {
        return new PaintRect(rect.Left.ToSingle(), rect.Top.ToSingle(), rect.Right.ToSingle(), rect.Bottom.ToSingle());
    }

    // Moves the edges to whole pixels, so that neighboring boxes touch each other.
    public static PaintRect Snap(PhysicalRect rect)
    {
        return FromSize(
            rect.Left.ToNearestInteger(),
            rect.Top.ToNearestInteger(),
            LayoutUnit.SnapSize(rect.Size.Width, rect.Left),
            LayoutUnit.SnapSize(rect.Size.Height, rect.Top));
    }

    public PaintRect Move(float x, float y)
    {
        return new PaintRect(Left + x, Top + y, Right + x, Bottom + y);
    }

    // Moves all edges to the outside, or to the inside if the numbers are negative.
    public PaintRect Expand(EdgeWidths widths)
    {
        return new PaintRect(Left - widths.Left, Top - widths.Top, Right + widths.Right, Bottom + widths.Bottom);
    }

    public PaintRect Expand(float distance)
    {
        return Expand(new EdgeWidths(distance));
    }

    // The smallest area on whole pixels around this one
    public PaintRect RoundUp()
    {
        return new PaintRect(MathF.Floor(Left), MathF.Floor(Top), MathF.Ceiling(Right), MathF.Ceiling(Bottom));
    }

    // The smallest area around this one that the layout could calculate as well
    public PaintRect RoundToLayoutUnits()
    {
        return new PaintRect(
            LayoutUnit.Floor(Left).ToSingle(),
            LayoutUnit.Floor(Top).ToSingle(),
            LayoutUnit.Ceiling(Right).ToSingle(),
            LayoutUnit.Ceiling(Bottom).ToSingle());
    }

    // The smallest area of the layout around this one
    public PhysicalRect ToPhysicalRect()
    {
        var offset = new PhysicalOffset(LayoutUnit.Floor(Left), LayoutUnit.Floor(Top));
        return new PhysicalRect(offset, new PhysicalSize(LayoutUnit.Ceiling(Right) - offset.Left, LayoutUnit.Ceiling(Bottom) - offset.Top));
    }

    public PaintRect Unite(PaintRect other)
    {
        if (other.IsEmpty)
        {
            return this;
        }

        return IsEmpty
            ? other
            : new PaintRect(MathF.Min(Left, other.Left), MathF.Min(Top, other.Top), MathF.Max(Right, other.Right), MathF.Max(Bottom, other.Bottom));
    }

    // The smallest area around this one and a point, even if this one is empty
    public PaintRect Include(Vector2 point)
    {
        return new PaintRect(MathF.Min(Left, point.X), MathF.Min(Top, point.Y), MathF.Max(Right, point.X), MathF.Max(Bottom, point.Y));
    }

    public PaintRect Intersect(PaintRect other)
    {
        var result = new PaintRect(
            MathF.Max(Left, other.Left),
            MathF.Max(Top, other.Top),
            MathF.Min(Right, other.Right),
            MathF.Min(Bottom, other.Bottom));
        return result.IsEmpty
            ? default
            : result;
    }

    public bool Intersects(PaintRect other)
    {
        return Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
    }

    // The left and the top edge belong to the area, but not the others.
    public bool Contains(Vector2 point)
    {
        return point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;
    }

    public bool Contains(PaintRect other)
    {
        return Left <= other.Left && Top <= other.Top && Right >= other.Right && Bottom >= other.Bottom;
    }

    public PaintRect Transform(Matrix3x2 matrix)
    {
        return matrix.IsIdentity
            ? this
            : Transform(new Matrix4x4(matrix));
    }

    // The smallest area around the four corners after a transformation
    public PaintRect Transform(Matrix4x4 matrix)
    {
        var minimum = new Vector2(float.MaxValue);
        var maximum = new Vector2(float.MinValue);
        foreach (var corner in (ReadOnlySpan<Vector2>)[TopLeft, TopRight, BottomRight, BottomLeft])
        {
            var point = Vector4.Transform(new Vector4(corner, 0, 1), matrix);
            if (point.W <= 0)
            {
                // The corner is behind the viewer, so any place is possible.
                return Everything;
            }

            var place = new Vector2(point.X, point.Y) / point.W;
            minimum = Vector2.Min(minimum, place);
            maximum = Vector2.Max(maximum, place);
        }

        return new PaintRect(minimum.X, minimum.Y, maximum.X, maximum.Y);
    }

    public bool Equals(PaintRect other)
    {
        return Left == other.Left && Top == other.Top && Right == other.Right && Bottom == other.Bottom;
    }

    public override bool Equals(object? obj)
    {
        return obj is PaintRect other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Left, Top, Right, Bottom);
    }

    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"[{Left} {Top} {Width} {Height}]");
    }

    public static bool operator ==(PaintRect left, PaintRect right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(PaintRect left, PaintRect right)
    {
        return !left.Equals(right);
    }
}
