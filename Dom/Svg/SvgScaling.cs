namespace HyperText.Dom.Svg;

/// <summary>
/// How large an image is if its proportions are different from those of the available area.
/// </summary>
public enum SvgScaling
{
    /// <summary><c>meet</c>: the whole image is visible.</summary>
    Contain,

    /// <summary>
    /// <c>slice</c>: the image fills the whole area, and a part of it is cut off.
    /// </summary>
    Cover,
}
