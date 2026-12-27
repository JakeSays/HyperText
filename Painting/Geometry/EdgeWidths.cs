namespace Std.Html.Painting.Geometry;

// A distance for each side of a rectangle, in device pixels.
internal readonly struct EdgeWidths
{
    public float Top { get; }

    public float Right { get; }

    public float Bottom { get; }

    public float Left { get; }

    public bool IsZero => Top == 0 && Right == 0 && Bottom == 0 && Left == 0;

    public EdgeWidths(float width)
        : this(width, width, width, width)
    {
    }

    public EdgeWidths(float top, float right, float bottom, float left)
    {
        Top = top;
        Right = right;
        Bottom = bottom;
        Left = left;
    }

    public static EdgeWidths operator +(EdgeWidths left, EdgeWidths right)
    {
        return new EdgeWidths(left.Top + right.Top, left.Right + right.Right, left.Bottom + right.Bottom, left.Left + right.Left);
    }

    public static EdgeWidths operator -(EdgeWidths left, EdgeWidths right)
    {
        return left + (right * -1);
    }

    public static EdgeWidths operator *(EdgeWidths widths, float factor)
    {
        return new EdgeWidths(widths.Top * factor, widths.Right * factor, widths.Bottom * factor, widths.Left * factor);
    }
}
