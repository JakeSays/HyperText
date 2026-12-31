// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A light that is far away.</summary>
public sealed partial class SvgFilterDistantLightElement : SvgElement
{
    /// <summary>
    /// The number in the <c>azimuth</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double Azimuth
    {
        get => GetNumber("azimuth", 0);
        set => SetNumber("azimuth", value);
    }

    /// <summary>
    /// The number in the <c>elevation</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double Elevation
    {
        get => GetNumber("elevation", 0);
        set => SetNumber("elevation", value);
    }

    internal SvgFilterDistantLightElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
