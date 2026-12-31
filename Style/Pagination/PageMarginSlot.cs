namespace HyperText.Style.Pagination;

// The 16 boxes around the content of a printed page. They are painted in this order, clockwise from
// the corner at the top left.
internal enum PageMarginSlot : byte
{
    TopLeftCorner,
    TopLeft,
    TopCenter,
    TopRight,
    TopRightCorner,
    RightTop,
    RightMiddle,
    RightBottom,
    BottomRightCorner,
    BottomRight,
    BottomCenter,
    BottomLeft,
    BottomLeftCorner,
    LeftBottom,
    LeftMiddle,
    LeftTop,
}
