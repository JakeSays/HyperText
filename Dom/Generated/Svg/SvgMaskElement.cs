// CodeGenerator produced this file from css-masking.idl and ElementClasses.txt. Change them and run
// the tool again.

namespace HyperText.Dom.Svg;

/// <summary>An image that decides how transparent another element is.</summary>
public sealed partial class SvgMaskElement : SvgElement
{
    /// <summary>
    /// The keyword in the <c>maskUnits</c> attribute. If this is missing or not valid, the value is
    /// <c>objectBoundingBox</c>.
    /// </summary>
    public SvgUnits MaskUnits
    {
        get => GetKeyword("maskUnits", SvgKeywords.Units, SvgUnits.ObjectBoundingBox);
        set => SetKeyword("maskUnits", SvgKeywords.Units, value);
    }

    /// <summary>
    /// The keyword in the <c>maskContentUnits</c> attribute. If this is missing or not valid, the
    /// value is <c>userSpaceOnUse</c>.
    /// </summary>
    public SvgUnits MaskContentUnits
    {
        get => GetKeyword("maskContentUnits", SvgKeywords.Units, SvgUnits.UserSpaceOnUse);
        set => SetKeyword("maskContentUnits", SvgKeywords.Units, value);
    }

    /// <summary>
    /// The length in the <c>x</c> attribute. If this is missing or not valid, the value is
    /// <c>-10%</c>.
    /// </summary>
    public SvgLength X
    {
        get => GetLength("x", new(-10, LengthUnit.Percentage));
        set => SetText("x", value.ToString());
    }

    /// <summary>
    /// The length in the <c>y</c> attribute. If this is missing or not valid, the value is
    /// <c>-10%</c>.
    /// </summary>
    public SvgLength Y
    {
        get => GetLength("y", new(-10, LengthUnit.Percentage));
        set => SetText("y", value.ToString());
    }

    /// <summary>
    /// The length in the <c>width</c> attribute. If this is missing or not valid, the value is
    /// <c>120%</c>.
    /// </summary>
    public SvgLength Width
    {
        get => GetLength("width", new(120, LengthUnit.Percentage));
        set => SetText("width", value.ToString());
    }

    /// <summary>
    /// The length in the <c>height</c> attribute. If this is missing or not valid, the value is
    /// <c>120%</c>.
    /// </summary>
    public SvgLength Height
    {
        get => GetLength("height", new(120, LengthUnit.Percentage));
        set => SetText("height", value.ToString());
    }

    internal SvgMaskElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
