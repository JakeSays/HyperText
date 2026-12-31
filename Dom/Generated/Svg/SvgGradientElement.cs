// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

/// <summary>The base of the gradients of SVG.</summary>
public abstract partial class SvgGradientElement : SvgElement
{
    /// <summary>
    /// The keyword in the <c>gradientUnits</c> attribute. If this is missing or not valid, the
    /// value is <c>objectBoundingBox</c>.
    /// </summary>
    public SvgUnits GradientUnits
    {
        get => GetKeyword("gradientUnits", SvgKeywords.Units, SvgUnits.ObjectBoundingBox);
        set => SetKeyword("gradientUnits", SvgKeywords.Units, value);
    }

    /// <summary>
    /// The transformations in the <c>gradientTransform</c> attribute. If this is missing or not
    /// valid, the list is empty.
    /// </summary>
    public ImmutableArray<SvgTransform> GradientTransforms
    {
        get => GetTransforms("gradientTransform");
        set => SetText("gradientTransform", SvgValues.Join(value));
    }

    /// <summary>
    /// The keyword in the <c>spreadMethod</c> attribute. If this is missing or not valid, the value
    /// is <c>pad</c>.
    /// </summary>
    public SvgSpreadMethod SpreadMethod
    {
        get => GetKeyword("spreadMethod", SvgKeywords.SpreadMethod, SvgSpreadMethod.Pad);
        set => SetKeyword("spreadMethod", SvgKeywords.SpreadMethod, value);
    }

    /// <summary>
    /// The text of the <c>href</c> or <c>xlink:href</c> attribute, or an empty string.
    /// </summary>
    public string Href
    {
        get => LinkText ?? "";
        set => ChangeLinkText(value);
    }

    private protected SvgGradientElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
