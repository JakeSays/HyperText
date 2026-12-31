// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that moves an image.</summary>
public sealed partial class SvgFilterOffsetElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>
    /// The number in the <c>dx</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double OffsetX
    {
        get => GetNumber("dx", 0);
        set => SetNumber("dx", value);
    }

    /// <summary>
    /// The number in the <c>dy</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double OffsetY
    {
        get => GetNumber("dy", 0);
        set => SetNumber("dy", value);
    }

    internal SvgFilterOffsetElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
