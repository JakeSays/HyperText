// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A light that shines in all directions.</summary>
public sealed partial class SvgFilterPointLightElement : SvgElement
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

    internal SvgFilterPointLightElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
