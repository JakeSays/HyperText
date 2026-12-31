// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>A script inside of an SVG image. It never runs.</summary>
public sealed partial class SvgScriptElement : SvgElement
{
    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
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

    internal SvgScriptElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
