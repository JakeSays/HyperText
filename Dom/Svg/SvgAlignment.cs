namespace HyperText.Dom.Svg;

/// <summary>
/// Where an image is placed if its proportions are different from those of the available area.
/// </summary>
public enum SvgAlignment
{
    /// <summary><c>xMidYMid</c>: in the middle, which is the usual place.</summary>
    Center,

    /// <summary><c>none</c>: the image is stretched, so that it fills the area exactly.</summary>
    None,

    /// <summary><c>xMinYMin</c>: at the top left.</summary>
    TopLeft,

    /// <summary><c>xMidYMin</c>: at the top.</summary>
    Top,

    /// <summary><c>xMaxYMin</c>: at the top right.</summary>
    TopRight,

    /// <summary><c>xMinYMid</c>: at the left side.</summary>
    Left,

    /// <summary><c>xMaxYMid</c>: at the right side.</summary>
    Right,

    /// <summary><c>xMinYMax</c>: at the bottom left.</summary>
    BottomLeft,

    /// <summary><c>xMidYMax</c>: at the bottom.</summary>
    Bottom,

    /// <summary><c>xMaxYMax</c>: at the bottom right.</summary>
    BottomRight,
}
