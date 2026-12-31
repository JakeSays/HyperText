// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A video or a sound.</summary>
public abstract partial class MediaElement : HtmlElement
{
    /// <summary>
    /// The absolute URI from the <c>src</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Source
    {
        get => GetUri(HtmlAttribute.Src);
        set => SetAttribute(HtmlAttribute.Src, value);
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
    /// The keyword in the <c>preload</c> attribute: <c>none</c>, <c>metadata</c> or <c>auto</c>.
    /// This is <c>metadata</c> if the attribute is missing, <c>auto</c> if it is empty, and
    /// <c>metadata</c> if it has another value.
    /// </summary>
    public string Preload
    {
        get => AttributeKeywords.MediaPreload.Find(GetAttribute(HtmlAttribute.Preload)) ?? "";
        set => SetAttribute(HtmlAttribute.Preload, value);
    }

    /// <summary>Whether the element has the <c>autoplay</c> attribute.</summary>
    public bool StartsAutomatically
    {
        get => HasAttribute(HtmlAttribute.Autoplay);
        set => SetFlag(HtmlAttribute.Autoplay, value);
    }

    /// <summary>Whether the element has the <c>loop</c> attribute.</summary>
    public bool IsLooping
    {
        get => HasAttribute(HtmlAttribute.Loop);
        set => SetFlag(HtmlAttribute.Loop, value);
    }

    /// <summary>Whether the element has the <c>controls</c> attribute.</summary>
    public bool HasControls
    {
        get => HasAttribute(HtmlAttribute.Controls);
        set => SetFlag(HtmlAttribute.Controls, value);
    }

    /// <summary>Whether the element has the <c>muted</c> attribute.</summary>
    public bool IsMutedByDefault
    {
        get => HasAttribute(HtmlAttribute.Muted);
        set => SetFlag(HtmlAttribute.Muted, value);
    }

    /// <summary>
    /// The keyword in the <c>loading</c> attribute: <c>lazy</c> or <c>eager</c>. This is
    /// <c>eager</c> if the attribute is missing or has another value.
    /// </summary>
    public string Loading
    {
        get => AttributeKeywords.Loading.Find(GetAttribute(HtmlAttribute.Loading)) ?? "";
        set => SetAttribute(HtmlAttribute.Loading, value);
    }

    private protected MediaElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
