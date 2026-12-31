namespace HyperText.Layout.Svg;

// What a percentage in SVG relates to.
internal enum SvgAxis
{
    // The width of the viewport
    Horizontal,

    // Its height
    Vertical,

    // Its diagonal, divided by the square root of two. For a square, this is the same as the other
    // two.
    Diagonal,
}
