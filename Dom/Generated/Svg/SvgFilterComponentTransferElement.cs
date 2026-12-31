// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that changes each color component.</summary>
public sealed partial class SvgFilterComponentTransferElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    internal SvgFilterComponentTransferElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
