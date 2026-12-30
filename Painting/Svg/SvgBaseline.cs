namespace HyperText.Painting.Svg;

// The line of a font that the coordinates of an SVG text relate to.
internal enum SvgBaseline
{
    // The usual line below the letters
    Alphabetic,
    Central,

    // The lower edge
    TextBottom,

    // The lower edge of Chinese characters
    Ideographic,

    // The middle of the letter "x"
    XMiddle,
    Mathematical,

    // The upper line of Indic scripts
    Hanging,

    // The upper edge
    TextTop,
}
