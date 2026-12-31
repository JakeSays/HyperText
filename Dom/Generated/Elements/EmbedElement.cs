// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>Content for a plug-in.</summary>
public sealed partial class EmbedElement : HtmlElement
{
    /// <summary>
    /// The absolute URI from the <c>src</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Source
    {
        get => GetUri(HtmlAttribute.Src);
        set => SetAttribute(HtmlAttribute.Src, value);
    }

    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    /// <summary>The <c>width</c> attribute, or an empty string.</summary>
    public string Width
    {
        get => GetAttribute(HtmlAttribute.Width) ?? "";
        set => SetAttribute(HtmlAttribute.Width, value);
    }

    /// <summary>The <c>height</c> attribute, or an empty string.</summary>
    public string Height
    {
        get => GetAttribute(HtmlAttribute.Height) ?? "";
        set => SetAttribute(HtmlAttribute.Height, value);
    }

    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
    }

    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    internal EmbedElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
