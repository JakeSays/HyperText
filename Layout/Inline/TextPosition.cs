using System.Numerics;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// Where a text is drawn. All places inside of a text are those of a horizontal line, and a vertical
// line is turned afterward. As in Chrome, both start at the same place, because dots and dashes
// start at a whole number.
internal readonly struct TextPosition
{
    // The upper left corner of the text
    public PhysicalOffset Offset { get; }

    // The length of the line in its own direction
    public LayoutUnit Length { get; }

    public bool IsVertical { get; }

    // From the coordinates of the horizontal line to those around the text
    public Matrix3x2 Rotation { get; }

    private TextPosition(PhysicalOffset offset, PhysicalSize size, CssWritingDirection direction)
    {
        Offset = offset;
        IsVertical = !direction.IsHorizontal;
        Length = IsVertical
            ? size.Height
            : size.Width;
        Rotation = IsVertical
            ? CreateRotation(direction, new PhysicalRect(offset, size))
            : Matrix3x2.Identity;
    }

    // A text in a line. The parent is the line or the inline element that contains the text. Its
    // position decides about the rounding, so that all texts in it are on the same baseline. The
    // direction is that of the block.
    public static TextPosition Create(LineItem item, CssWritingDirection direction, PhysicalOffset blockOffset, LayoutUnit parentTop)
    {
        var lineTop = blockOffset.Top + parentTop;
        var offset = blockOffset + item.Rect.Offset;
        offset.Top += LayoutUnit.FromPixels(lineTop.ToNearestInteger()) - lineTop;
        return new TextPosition(offset, item.Rect.Size, direction);
    }

    // The box around combined characters, which counts like a single character of a vertical text
    public static TextPosition CreateForCombinedText(PhysicalRect rect, CssWritingDirection direction)
    {
        return new TextPosition(rect.Offset, rect.Size, direction);
    }

    // The start of the letters on the baseline, for the first font of the style
    public Vector2 FindBaselineStart(FontMetrics metrics)
    {
        return new Vector2(Offset.Left.ToSingle(), (Offset.Top + metrics.Ascent).ToSingle());
    }

    private static Matrix3x2 CreateRotation(CssWritingDirection direction, PhysicalRect rect)
    {
        var left = rect.Left.ToSingle();
        var top = rect.Top.ToSingle();
        return direction.WritingMode is CssValueKeyword.SidewaysLr
            ? new Matrix3x2(0, -1, 1, 0, left - top, rect.Bottom.ToSingle() + left)
            : new Matrix3x2(0, 1, -1, 0, rect.Right.ToSingle() + top, top - left);
    }
}
