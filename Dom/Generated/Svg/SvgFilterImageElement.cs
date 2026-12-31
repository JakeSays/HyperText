// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that loads another image.</summary>
public sealed partial class SvgFilterImageElement : SvgFilterPrimitiveElement
{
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
    /// This is an empty string if the attribute is missing, and <c>anonymous</c> if it has another
    /// value.
    /// </summary>
    public string CrossOrigin
    {
        get => AttributeKeywords.CrossOrigin.Find(GetAttribute(HtmlAttribute.Crossorigin)) ?? "";
        set => SetAttribute(HtmlAttribute.Crossorigin, value);
    }

    /// <summary>
    /// The text of the <c>href</c> or <c>xlink:href</c> attribute, or an empty string.
    /// </summary>
    public string Href
    {
        get => LinkText ?? "";
        set => ChangeLinkText(value);
    }

    internal SvgFilterImageElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
