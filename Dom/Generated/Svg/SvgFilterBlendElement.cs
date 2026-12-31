// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that mixes the colors of two images.</summary>
public sealed partial class SvgFilterBlendElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>The <c>in2</c> attribute, or an empty string.</summary>
    public string Input2
    {
        get => GetText("in2");
        set => SetText("in2", value);
    }

    /// <summary>
    /// The keyword in the <c>mode</c> attribute. If this is missing or not valid, the value is
    /// <c>normal</c>.
    /// </summary>
    public SvgBlendMode Mode
    {
        get => GetKeyword("mode", SvgKeywords.BlendMode, SvgBlendMode.Normal);
        set => SetKeyword("mode", SvgKeywords.BlendMode, value);
    }

    internal SvgFilterBlendElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
