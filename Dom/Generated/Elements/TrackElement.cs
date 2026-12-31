// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>Subtitles or other text for a video or a sound.</summary>
public sealed partial class TrackElement : HtmlElement
{
    /// <summary>
    /// The keyword in the <c>kind</c> attribute: <c>subtitles</c>, <c>captions</c>,
    /// <c>descriptions</c>, <c>chapters</c> or <c>metadata</c>. This is <c>subtitles</c> if the
    /// attribute is missing, and <c>metadata</c> if it has another value.
    /// </summary>
    public string TextKind
    {
        get => AttributeKeywords.TrackKind.Find(GetAttribute(HtmlAttribute.Kind)) ?? "";
        set => SetAttribute(HtmlAttribute.Kind, value);
    }

    /// <summary>
    /// The absolute URI from the <c>src</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Source
    {
        get => GetUri(HtmlAttribute.Src);
        set => SetAttribute(HtmlAttribute.Src, value);
    }

    /// <summary>The <c>srclang</c> attribute, or an empty string.</summary>
    public string SourceLanguage
    {
        get => GetAttribute(HtmlAttribute.Srclang) ?? "";
        set => SetAttribute(HtmlAttribute.Srclang, value);
    }

    /// <summary>The <c>label</c> attribute, or an empty string.</summary>
    public string Label
    {
        get => GetAttribute(HtmlAttribute.Label) ?? "";
        set => SetAttribute(HtmlAttribute.Label, value);
    }

    /// <summary>Whether the element has the <c>default</c> attribute.</summary>
    public bool IsDefault
    {
        get => HasAttribute(HtmlAttribute.Default);
        set => SetFlag(HtmlAttribute.Default, value);
    }

    internal TrackElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
