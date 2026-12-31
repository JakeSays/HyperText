// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A filter that changes the image of an element.</summary>
public sealed partial class SvgFilterElement : SvgElement
{
    /// <summary>
    /// The keyword in the <c>filterUnits</c> attribute. If this is missing or not valid, the value
    /// is <c>objectBoundingBox</c>.
    /// </summary>
    public SvgUnits FilterUnits
    {
        get => GetKeyword("filterUnits", SvgKeywords.Units, SvgUnits.ObjectBoundingBox);
        set => SetKeyword("filterUnits", SvgKeywords.Units, value);
    }

    /// <summary>
    /// The keyword in the <c>primitiveUnits</c> attribute. If this is missing or not valid, the
    /// value is <c>userSpaceOnUse</c>.
    /// </summary>
    public SvgUnits PrimitiveUnits
    {
        get => GetKeyword("primitiveUnits", SvgKeywords.Units, SvgUnits.UserSpaceOnUse);
        set => SetKeyword("primitiveUnits", SvgKeywords.Units, value);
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

    internal SvgFilterElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
