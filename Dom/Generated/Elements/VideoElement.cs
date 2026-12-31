// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A video.</summary>
public sealed partial class VideoElement : MediaElement
{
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

    /// <summary>
    /// The absolute URI from the <c>poster</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Poster
    {
        get => GetUri(HtmlAttribute.Poster);
        set => SetAttribute(HtmlAttribute.Poster, value);
    }

    /// <summary>Whether the element has the <c>playsinline</c> attribute.</summary>
    public bool PlaysInline
    {
        get => HasAttribute(HtmlAttribute.Playsinline);
        set => SetFlag(HtmlAttribute.Playsinline, value);
    }

    internal VideoElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
