// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A light that shines in one direction.</summary>
public sealed partial class SvgFilterSpotLightElement : SvgElement
{
    /// <summary>
    /// The number in the <c>x</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double X
    {
        get => GetNumber("x", 0);
        set => SetNumber("x", value);
    }

    /// <summary>
    /// The number in the <c>y</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double Y
    {
        get => GetNumber("y", 0);
        set => SetNumber("y", value);
    }

    /// <summary>
    /// The number in the <c>z</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double Z
    {
        get => GetNumber("z", 0);
        set => SetNumber("z", value);
    }

    /// <summary>
    /// The number in the <c>pointsAtX</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double PointsAtX
    {
        get => GetNumber("pointsAtX", 0);
        set => SetNumber("pointsAtX", value);
    }

    /// <summary>
    /// The number in the <c>pointsAtY</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double PointsAtY
    {
        get => GetNumber("pointsAtY", 0);
        set => SetNumber("pointsAtY", value);
    }

    /// <summary>
    /// The number in the <c>pointsAtZ</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double PointsAtZ
    {
        get => GetNumber("pointsAtZ", 0);
        set => SetNumber("pointsAtZ", value);
    }

    /// <summary>
    /// The number in the <c>specularExponent</c> attribute. If this is missing or not valid, the
    /// value is <c>1</c>.
    /// </summary>
    public double SpecularExponent
    {
        get => GetNumber("specularExponent", 1);
        set => SetNumber("specularExponent", value);
    }

    /// <summary>
    /// The number in the <c>limitingConeAngle</c> attribute. If this is missing or not valid, the
    /// value is <c>0</c>.
    /// </summary>
    public double LimitingConeAngle
    {
        get => GetNumber("limitingConeAngle", 0);
        set => SetNumber("limitingConeAngle", value);
    }

    internal SvgFilterSpotLightElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
