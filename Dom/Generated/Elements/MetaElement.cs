// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A property of a document, such as its author or its encoding.</summary>
public sealed partial class MetaElement : HtmlElement
{
    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>The <c>http-equiv</c> attribute, or an empty string.</summary>
    public string HttpEquivalent
    {
        get => GetAttribute(HtmlAttribute.HttpEquiv) ?? "";
        set => SetAttribute(HtmlAttribute.HttpEquiv, value);
    }

    /// <summary>The <c>content</c> attribute, or an empty string.</summary>
    public string Content
    {
        get => GetAttribute(HtmlAttribute.Content) ?? "";
        set => SetAttribute(HtmlAttribute.Content, value);
    }

    /// <summary>The <c>media</c> attribute, or an empty string.</summary>
    public string Media
    {
        get => GetAttribute(HtmlAttribute.Media) ?? "";
        set => SetAttribute(HtmlAttribute.Media, value);
    }

    /// <summary>The <c>scheme</c> attribute, or an empty string.</summary>
    public string Scheme
    {
        get => GetAttribute(HtmlAttribute.Scheme) ?? "";
        set => SetAttribute(HtmlAttribute.Scheme, value);
    }

    internal MetaElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
