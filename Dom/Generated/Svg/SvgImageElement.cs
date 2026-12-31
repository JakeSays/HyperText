// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>An image inside of an SVG image.</summary>
public sealed partial class SvgImageElement : SvgGraphicsElement
{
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
    /// The size and the place of the image, from the <c>preserveAspectRatio</c> attribute.
    /// </summary>
    public SvgAspectRatio AspectRatio
    {
        get => GetAspectRatio("preserveAspectRatio");
        set => SetText("preserveAspectRatio", value.ToString());
    }

    /// <summary>
    /// The keyword in the <c>crossorigin</c> attribute: <c>anonymous</c> or <c>use-credentials</c>.
    /// This is null if the attribute is missing, and <c>anonymous</c> if it has another value.
    /// </summary>
    public string? CrossOrigin
    {
        get => AttributeKeywords.CrossOrigin.Find(GetAttribute(HtmlAttribute.Crossorigin));
        set => SetOptionalAttribute(HtmlAttribute.Crossorigin, value);
    }

    /// <summary>
    /// The keyword in the <c>referrerpolicy</c> attribute: <c>no-referrer</c>,
    /// <c>no-referrer-when-downgrade</c>, <c>same-origin</c>, <c>origin</c>, <c>strict-origin</c>,
    /// <c>origin-when-cross-origin</c>, <c>strict-origin-when-cross-origin</c> or
    /// <c>unsafe-url</c>. This is an empty string if the attribute is missing or has another value.
    /// </summary>
    public string ReferrerPolicy
    {
        get => AttributeKeywords.ReferrerPolicy.Find(GetAttribute(HtmlAttribute.Referrerpolicy)) ?? "";
        set => SetAttribute(HtmlAttribute.Referrerpolicy, value);
    }

    /// <summary>
    /// The text of the <c>href</c> or <c>xlink:href</c> attribute, or an empty string.
    /// </summary>
    public string Href
    {
        get => LinkText ?? "";
        set => ChangeLinkText(value);
    }

    internal SvgImageElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
