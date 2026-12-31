// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

using System.Collections.Immutable;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

/// <summary>An image that fills a shape by repetition.</summary>
public sealed partial class SvgPatternElement : SvgElement
{
    /// <summary>
    /// The keyword in the <c>patternUnits</c> attribute. If this is missing or not valid, the value
    /// is <c>objectBoundingBox</c>.
    /// </summary>
    public SvgUnits PatternUnits
    {
        get => GetKeyword("patternUnits", SvgKeywords.Units, SvgUnits.ObjectBoundingBox);
        set => SetKeyword("patternUnits", SvgKeywords.Units, value);
    }

    /// <summary>
    /// The keyword in the <c>patternContentUnits</c> attribute. If this is missing or not valid,
    /// the value is <c>userSpaceOnUse</c>.
    /// </summary>
    public SvgUnits PatternContentUnits
    {
        get => GetKeyword("patternContentUnits", SvgKeywords.Units, SvgUnits.UserSpaceOnUse);
        set => SetKeyword("patternContentUnits", SvgKeywords.Units, value);
    }

    /// <summary>
    /// The transformations in the <c>patternTransform</c> attribute. If this is missing or not
    /// valid, the list is empty.
    /// </summary>
    public ImmutableArray<SvgTransform> PatternTransforms
    {
        get => GetTransforms("patternTransform");
        set => SetText("patternTransform", SvgValues.Join(value));
    }

    /// <summary>
    /// The length in the <c>x</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength X
    {
        get => GetLength("x", 0);
        set => SetText("x", value.ToString());
    }

    /// <summary>
    /// The length in the <c>y</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength Y
    {
        get => GetLength("y", 0);
        set => SetText("y", value.ToString());
    }

    /// <summary>
    /// The length in the <c>width</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength Width
    {
        get => GetLength("width", 0);
        set => SetText("width", value.ToString());
    }

    /// <summary>
    /// The length in the <c>height</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength Height
    {
        get => GetLength("height", 0);
        set => SetText("height", value.ToString());
    }

    /// <summary>
    /// The rectangle in the <c>viewBox</c> attribute, or null if this is missing or not valid.
    /// </summary>
    public DomRectangle? ViewBox
    {
        get => GetRectangle("viewBox");
        set => SetOptionalText("viewBox", value?.ToString());
    }

    /// <summary>
    /// The size and the place of the image, from the <c>preserveAspectRatio</c> attribute.
    /// </summary>
    public SvgAspectRatio AspectRatio
    {
        get => GetAspectRatio("preserveAspectRatio");
        set => SetText("preserveAspectRatio", value.ToString());
    }

    /// <summary>
    /// The text of the <c>href</c> or <c>xlink:href</c> attribute, or an empty string.
    /// </summary>
    public string Href
    {
        get => LinkText ?? "";
        set => ChangeLinkText(value);
    }

    internal SvgPatternElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
