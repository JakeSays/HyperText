// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>The base of the shapes of SVG.</summary>
public abstract partial class SvgGeometryElement : SvgGraphicsElement
{
    /// <summary>
    /// The number in the <c>pathLength</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double PathLength
    {
        get => GetNumber("pathLength", 0);
        set => SetNumber("pathLength", value);
    }

    private protected SvgGeometryElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
