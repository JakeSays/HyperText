// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A link that covers an area of an image.</summary>
public sealed partial class AreaElement : HyperlinkElement
{
    /// <summary>The <c>alt</c> attribute, or an empty string.</summary>
    public string AlternativeText
    {
        get => GetAttribute(HtmlAttribute.Alt) ?? "";
        set => SetAttribute(HtmlAttribute.Alt, value);
    }

    /// <summary>The <c>coords</c> attribute, or an empty string.</summary>
    public string Coordinates
    {
        get => GetAttribute(HtmlAttribute.Coords) ?? "";
        set => SetAttribute(HtmlAttribute.Coords, value);
    }

    /// <summary>The <c>shape</c> attribute, or an empty string.</summary>
    public string Shape
    {
        get => GetAttribute(HtmlAttribute.Shape) ?? "";
        set => SetAttribute(HtmlAttribute.Shape, value);
    }

    /// <summary>The <c>download</c> attribute, or an empty string.</summary>
    public string Download
    {
        get => GetAttribute(HtmlAttribute.Download) ?? "";
        set => SetAttribute(HtmlAttribute.Download, value);
    }

    /// <summary>The <c>ping</c> attribute, or an empty string.</summary>
    public string Ping
    {
        get => GetAttribute(HtmlAttribute.Ping) ?? "";
        set => SetAttribute(HtmlAttribute.Ping, value);
    }

    /// <summary>The <c>rel</c> attribute, or an empty string.</summary>
    public string Relation
    {
        get => GetAttribute(HtmlAttribute.Rel) ?? "";
        set => SetAttribute(HtmlAttribute.Rel, value);
    }

    /// <summary>A live view of the words in the <c>rel</c> attribute.</summary>
    public TokenList RelationList => new(this, HtmlAttributeNames.Rel, SupportedTokens.HyperlinkRelations);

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

    /// <summary>Whether the element has the <c>nohref</c> attribute.</summary>
    public bool LacksHref
    {
        get => HasAttribute(HtmlAttribute.Nohref);
        set => SetFlag(HtmlAttribute.Nohref, value);
    }

    /// <summary>The <c>target</c> attribute, or an empty string.</summary>
    public string Target
    {
        get => GetAttribute(HtmlAttribute.Target) ?? "";
        set => SetAttribute(HtmlAttribute.Target, value);
    }

    internal AreaElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
