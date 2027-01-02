namespace HyperText.Layout.Svg;

/// <summary>
/// The line of a font that the coordinates of an SVG text relate to, as in the property
/// <c>dominant-baseline</c>.
/// </summary>
public enum SvgBaseline
{
    /// <summary>The usual line below the letters.</summary>
    Alphabetic,

    /// <summary>The middle between the upper and the lower edge.</summary>
    Central,

    /// <summary>The lower edge.</summary>
    TextBottom,

    /// <summary>The lower edge of Chinese characters.</summary>
    Ideographic,

    /// <summary>The middle of the letter "x".</summary>
    XMiddle,

    /// <summary>The line for mathematical signs.</summary>
    Mathematical,

    /// <summary>The upper line of Indic scripts.</summary>
    Hanging,

    /// <summary>The upper edge.</summary>
    TextTop,
}
