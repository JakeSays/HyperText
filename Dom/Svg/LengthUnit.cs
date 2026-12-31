namespace HyperText.Dom.Svg;

/// <summary>The unit of a length, as in style sheets.</summary>
public enum LengthUnit
{
    /// <summary>A number alone. In SVG, this is a pixel.</summary>
    None,

    /// <summary>A part of another length, usually of the size of the surrounding image.</summary>
    Percentage,

    /// <summary><c>px</c>, of which 96 are an inch.</summary>
    Pixel,

    /// <summary><c>cm</c></summary>
    Centimeter,

    /// <summary><c>mm</c></summary>
    Millimeter,

    /// <summary><c>q</c>, a quarter of a millimeter.</summary>
    QuarterMillimeter,

    /// <summary><c>in</c></summary>
    Inch,

    /// <summary><c>pt</c>, of which 72 are an inch.</summary>
    Point,

    /// <summary><c>pc</c>, which is 12 points.</summary>
    Pica,

    /// <summary><c>em</c>, the size of the font.</summary>
    Em,

    /// <summary><c>rem</c>, the size of the font of the outermost element.</summary>
    RootEm,

    /// <summary><c>ex</c>, the height of the letter "x".</summary>
    Ex,

    /// <summary>
    /// <c>rex</c>, the height of the letter "x" in the font of the outermost element.
    /// </summary>
    RootEx,

    /// <summary><c>cap</c>, the height of the capital letters.</summary>
    CapitalHeight,

    /// <summary>
    /// <c>rcap</c>, the height of the capital letters in the font of the outermost element.
    /// </summary>
    RootCapitalHeight,

    /// <summary><c>ch</c>, the width of the digit "0".</summary>
    CharacterWidth,

    /// <summary>
    /// <c>rch</c>, the width of the digit "0" in the font of the outermost element.
    /// </summary>
    RootCharacterWidth,

    /// <summary><c>ic</c>, the width of a Chinese character.</summary>
    IdeographWidth,

    /// <summary>
    /// <c>ric</c>, the width of a Chinese character in the font of the outermost element.
    /// </summary>
    RootIdeographWidth,

    /// <summary><c>lh</c>, the height of a line.</summary>
    LineHeight,

    /// <summary><c>rlh</c>, the height of a line of the outermost element.</summary>
    RootLineHeight,

    /// <summary><c>vw</c>, one percent of the width of the window.</summary>
    ViewportWidth,

    /// <summary><c>vh</c>, one percent of the height of the window.</summary>
    ViewportHeight,

    /// <summary><c>vi</c>, one percent of the window in the direction of a line.</summary>
    ViewportInlineSize,

    /// <summary><c>vb</c>, one percent of the window in the direction of the blocks.</summary>
    ViewportBlockSize,

    /// <summary><c>vmin</c>, one percent of the shorter side of the window.</summary>
    ViewportMinimum,

    /// <summary><c>vmax</c>, one percent of the longer side of the window.</summary>
    ViewportMaximum,

    /// <summary><c>svw</c>, one percent of the smallest possible width of the window.</summary>
    SmallViewportWidth,

    /// <summary><c>svh</c>, one percent of the smallest possible height of the window.</summary>
    SmallViewportHeight,

    /// <summary>
    /// <c>svi</c>, one percent of the smallest possible window in the direction of a line.
    /// </summary>
    SmallViewportInlineSize,

    /// <summary>
    /// <c>svb</c>, one percent of the smallest possible window in the direction of the blocks.
    /// </summary>
    SmallViewportBlockSize,

    /// <summary>
    /// <c>svmin</c>, one percent of the shorter side of the smallest possible window.
    /// </summary>
    SmallViewportMinimum,

    /// <summary>
    /// <c>svmax</c>, one percent of the longer side of the smallest possible window.
    /// </summary>
    SmallViewportMaximum,

    /// <summary><c>lvw</c>, one percent of the largest possible width of the window.</summary>
    LargeViewportWidth,

    /// <summary><c>lvh</c>, one percent of the largest possible height of the window.</summary>
    LargeViewportHeight,

    /// <summary>
    /// <c>lvi</c>, one percent of the largest possible window in the direction of a line.
    /// </summary>
    LargeViewportInlineSize,

    /// <summary>
    /// <c>lvb</c>, one percent of the largest possible window in the direction of the blocks.
    /// </summary>
    LargeViewportBlockSize,

    /// <summary>
    /// <c>lvmin</c>, one percent of the shorter side of the largest possible window.
    /// </summary>
    LargeViewportMinimum,

    /// <summary>
    /// <c>lvmax</c>, one percent of the longer side of the largest possible window.
    /// </summary>
    LargeViewportMaximum,

    /// <summary><c>dvw</c>, one percent of the current width of the window.</summary>
    DynamicViewportWidth,

    /// <summary><c>dvh</c>, one percent of the current height of the window.</summary>
    DynamicViewportHeight,

    /// <summary><c>dvi</c>, one percent of the current window in the direction of a line.</summary>
    DynamicViewportInlineSize,

    /// <summary>
    /// <c>dvb</c>, one percent of the current window in the direction of the blocks.
    /// </summary>
    DynamicViewportBlockSize,

    /// <summary><c>dvmin</c>, one percent of the shorter side of the current window.</summary>
    DynamicViewportMinimum,

    /// <summary><c>dvmax</c>, one percent of the longer side of the current window.</summary>
    DynamicViewportMaximum,

    /// <summary><c>cqw</c>, one percent of the width of the container.</summary>
    ContainerWidth,

    /// <summary><c>cqh</c>, one percent of the height of the container.</summary>
    ContainerHeight,

    /// <summary><c>cqi</c>, one percent of the container in the direction of a line.</summary>
    ContainerInlineSize,

    /// <summary><c>cqb</c>, one percent of the container in the direction of the blocks.</summary>
    ContainerBlockSize,

    /// <summary><c>cqmin</c>, one percent of the shorter side of the container.</summary>
    ContainerMinimum,

    /// <summary><c>cqmax</c>, one percent of the longer side of the container.</summary>
    ContainerMaximum,
}
