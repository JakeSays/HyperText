namespace HyperText.Css.Syntax;

// The units of CSS Values and Units, together with the units for sizes of containers and for
// flexible grid tracks.
internal enum CssUnit : byte
{
    Unknown,
    Number,

    // A number that has neither a fraction nor an exponent
    Integer,
    Percentage,

    // Lengths that depend on a font
    Em,
    Ex,
    Cap,
    Ch,
    Ic,
    Lh,
    Rem,
    Rex,
    Rcap,
    Rch,
    Ric,
    Rlh,

    // The unit "__qem" of old default style sheets. A margin with this unit can disappear in quirks
    // mode.
    QuirkyEm,

    // Lengths with a fixed size
    Pixel,
    Centimeter,
    Millimeter,
    QuarterMillimeter,
    Inch,
    Point,
    Pica,

    // A number that lacks a unit in an SVG attribute. The size is that of a pixel.
    UserUnit,

    // Lengths that depend on the size of the window
    ViewportWidth,
    ViewportHeight,
    ViewportInline,
    ViewportBlock,
    ViewportMinimum,
    ViewportMaximum,
    SmallViewportWidth,
    SmallViewportHeight,
    SmallViewportInline,
    SmallViewportBlock,
    SmallViewportMinimum,
    SmallViewportMaximum,
    LargeViewportWidth,
    LargeViewportHeight,
    LargeViewportInline,
    LargeViewportBlock,
    LargeViewportMinimum,
    LargeViewportMaximum,
    DynamicViewportWidth,
    DynamicViewportHeight,
    DynamicViewportInline,
    DynamicViewportBlock,
    DynamicViewportMinimum,
    DynamicViewportMaximum,

    // Lengths that depend on the size of a container
    ContainerWidth,
    ContainerHeight,
    ContainerInline,
    ContainerBlock,
    ContainerMinimum,
    ContainerMaximum,

    // Angles
    Degree,
    Radian,
    Gradian,
    Turn,

    // Times and frequencies
    Millisecond,
    Second,
    Hertz,
    Kilohertz,

    // Resolutions. "x" and "dppx" are the same, but each keeps its name.
    DotsPerPixel,
    PixelRatio,
    DotsPerInch,
    DotsPerCentimeter,

    // The unit "fr"
    Fraction,
}
