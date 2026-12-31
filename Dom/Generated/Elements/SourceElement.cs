// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>One of the sources of a picture, a video or a sound.</summary>
public sealed partial class SourceElement : HtmlElement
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

    /// <summary>The <c>srcset</c> attribute, or an empty string.</summary>
    public string SourceSet
    {
        get => GetAttribute(HtmlAttribute.Srcset) ?? "";
        set => SetAttribute(HtmlAttribute.Srcset, value);
    }

    /// <summary>The <c>sizes</c> attribute, or an empty string.</summary>
    public string Sizes
    {
        get => GetAttribute(HtmlAttribute.Sizes) ?? "";
        set => SetAttribute(HtmlAttribute.Sizes, value);
    }

    /// <summary>The <c>media</c> attribute, or an empty string.</summary>
    public string Media
    {
        get => GetAttribute(HtmlAttribute.Media) ?? "";
        set => SetAttribute(HtmlAttribute.Media, value);
    }

    /// <summary>
    /// The number in the <c>width</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int Width
    {
        get => GetNonNegativeInteger(HtmlAttribute.Width, 0);
        set => SetNonNegativeInteger(HtmlAttribute.Width, value, 0);
    }

    /// <summary>
    /// The number in the <c>height</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int Height
    {
        get => GetNonNegativeInteger(HtmlAttribute.Height, 0);
        set => SetNonNegativeInteger(HtmlAttribute.Height, value, 0);
    }

    internal SourceElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
