// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>The base of the elements of SVG that contain text.</summary>
public abstract partial class SvgTextContentElement : SvgGraphicsElement
{
    /// <summary>
    /// The length in the <c>textLength</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength TextLength
    {
        get => GetLength("textLength", 0);
        set => SetText("textLength", value.ToString());
    }

    /// <summary>
    /// The keyword in the <c>lengthAdjust</c> attribute. If this is missing or not valid, the value
    /// is <c>spacing</c>.
    /// </summary>
    public SvgLengthAdjustment LengthAdjustment
    {
        get => GetKeyword("lengthAdjust", SvgKeywords.LengthAdjustment, SvgLengthAdjustment.Spacing);
        set => SetKeyword("lengthAdjust", SvgKeywords.LengthAdjustment, value);
    }

    private protected SvgTextContentElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
