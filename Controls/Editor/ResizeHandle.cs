using System.Collections.Immutable;
using Avalonia;
using Avalonia.Input;

namespace HyperText.Controls.Editor;

// One of the small squares at the edges of a selected picture
internal sealed class ResizeHandle
{
    private const double Extent = 8;

    // Below this, the user could not find the picture anymore.
    private const double MinimumSize = 4;

    // The corners come first, because the squares of a small picture overlap.
    public static readonly ImmutableArray<ResizeHandle> All =
    [
        new(1, 1, StandardCursorType.BottomRightCorner),
        new(-1, 1, StandardCursorType.BottomLeftCorner),
        new(1, -1, StandardCursorType.TopRightCorner),
        new(-1, -1, StandardCursorType.TopLeftCorner),
        new(1, 0, StandardCursorType.RightSide),
        new(0, 1, StandardCursorType.BottomSide),
        new(-1, 0, StandardCursorType.LeftSide),
        new(0, -1, StandardCursorType.TopSide),
    ];

    // The side: -1 for left or top, 0 for the middle, and 1 for right or bottom
    private readonly int _horizontalSide;
    private readonly int _verticalSide;

    public StandardCursorType Cursor { get; }

    private ResizeHandle(int horizontalSide, int verticalSide, StandardCursorType cursor)
    {
        _horizontalSide = horizontalSide;
        _verticalSide = verticalSide;
        Cursor = cursor;
    }

    // The handle at a point, or null
    public static ResizeHandle? Find(Rect picture, Point point)
    {
        foreach (var handle in All)
        {
            if (handle.FindArea(picture).Contains(point))
            {
                return handle;
            }
        }

        return null;
    }

    public Rect FindArea(Rect picture)
    {
        var left = picture.Center.X + (_horizontalSide * picture.Width / 2);
        var top = picture.Center.Y + (_verticalSide * picture.Height / 2);
        return new Rect(left - (Extent / 2), top - (Extent / 2), Extent, Extent);
    }

    // The new place of a picture after the mouse has moved the handle. The corners keep the
    // proportions, and the sides do not.
    public Rect Resize(Rect picture, Vector distance)
    {
        var width = double.Max(MinimumSize, picture.Width + (_horizontalSide * distance.X));
        var height = double.Max(MinimumSize, picture.Height + (_verticalSide * distance.Y));
        if (_horizontalSide != 0 && _verticalSide != 0)
        {
            var factor = double.Max(width / picture.Width, height / picture.Height);
            width = picture.Width * factor;
            height = picture.Height * factor;
        }

        // The opposite side stays where it is.
        var left = _horizontalSide < 0
            ? picture.Right - width
            : picture.Left;
        var top = _verticalSide < 0
            ? picture.Bottom - height
            : picture.Top;
        return new Rect(left, top, width, height);
    }
}
