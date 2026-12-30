namespace HyperText.Dom.Svg;

/// <summary>What an <see cref="SvgTransform" /> does.</summary>
public enum SvgTransformKind
{
    /// <summary><c>matrix</c>: any transformation in the plane.</summary>
    Matrix,

    /// <summary><c>translate</c>: a movement.</summary>
    Translation,

    /// <summary><c>scale</c>: a change of the size.</summary>
    Scaling,

    /// <summary><c>rotate</c>: a rotation.</summary>
    Rotation,

    /// <summary><c>skewX</c>: a horizontal skew.</summary>
    HorizontalSkew,

    /// <summary><c>skewY</c>: a vertical skew.</summary>
    VerticalSkew,
}
