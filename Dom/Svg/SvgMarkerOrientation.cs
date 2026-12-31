namespace HyperText.Dom.Svg;

/// <summary>The direction of a marker.</summary>
public enum SvgMarkerOrientation
{
    /// <summary>A fixed angle.</summary>
    Angle,

    /// <summary><c>auto</c>: the direction of the line.</summary>
    Auto,

    /// <summary>
    /// <c>auto-start-reverse</c>: the direction of the line, and the opposite at its start.
    /// </summary>
    AutoStartReverse,
}
