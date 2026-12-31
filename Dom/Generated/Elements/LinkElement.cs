// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A connection with another resource, such as a style sheet.</summary>
public sealed partial class LinkElement : HtmlElement
{
    /// <summary>
    /// The absolute URI from the <c>href</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Href
    {
        get => GetUri(HtmlAttribute.Href);
        set => SetAttribute(HtmlAttribute.Href, value);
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

    /// <summary>The <c>rel</c> attribute, or an empty string.</summary>
    public string Relation
    {
        get => GetAttribute(HtmlAttribute.Rel) ?? "";
        set => SetAttribute(HtmlAttribute.Rel, value);
    }

    /// <summary>
    /// The keyword in the <c>as</c> attribute: <c>audio</c>, <c>audioworklet</c>, <c>document</c>,
    /// <c>embed</c>, <c>fetch</c>, <c>font</c>, <c>frame</c>, <c>iframe</c>, <c>image</c>,
    /// <c>json</c>, <c>manifest</c>, <c>object</c>, <c>paintworklet</c>, <c>report</c>,
    /// <c>script</c>, <c>serviceworker</c>, <c>sharedworker</c>, <c>style</c>, <c>text</c>,
    /// <c>track</c>, <c>video</c>, <c>webidentity</c>, <c>worker</c> or <c>xslt</c>. This is an
    /// empty string if the attribute is missing or has another value.
    /// </summary>
    public string As
    {
        get => AttributeKeywords.LinkDestination.Find(GetAttribute(HtmlAttribute.As)) ?? "";
        set => SetAttribute(HtmlAttribute.As, value);
    }

    /// <summary>A live view of the words in the <c>rel</c> attribute.</summary>
    public TokenList RelationList => new(this, HtmlAttributeNames.Rel, SupportedTokens.LinkRelations);

    /// <summary>The <c>media</c> attribute, or an empty string.</summary>
    public string Media
    {
        get => GetAttribute(HtmlAttribute.Media) ?? "";
        set => SetAttribute(HtmlAttribute.Media, value);
    }

    /// <summary>The <c>integrity</c> attribute, or an empty string.</summary>
    public string Integrity
    {
        get => GetAttribute(HtmlAttribute.Integrity) ?? "";
        set => SetAttribute(HtmlAttribute.Integrity, value);
    }

    /// <summary>The <c>hreflang</c> attribute, or an empty string.</summary>
    public string HrefLanguage
    {
        get => GetAttribute(HtmlAttribute.Hreflang) ?? "";
        set => SetAttribute(HtmlAttribute.Hreflang, value);
    }

    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    /// <summary>A live view of the words in the <c>sizes</c> attribute.</summary>
    public TokenList Sizes => new(this, HtmlAttributeNames.Sizes);

    /// <summary>The <c>imagesrcset</c> attribute, or an empty string.</summary>
    public string ImageSourceSet
    {
        get => GetAttribute(HtmlAttribute.Imagesrcset) ?? "";
        set => SetAttribute(HtmlAttribute.Imagesrcset, value);
    }

    /// <summary>The <c>imagesizes</c> attribute, or an empty string.</summary>
    public string ImageSizes
    {
        get => GetAttribute(HtmlAttribute.Imagesizes) ?? "";
        set => SetAttribute(HtmlAttribute.Imagesizes, value);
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

    /// <summary>A live view of the words in the <c>blocking</c> attribute.</summary>
    public TokenList Blocking => new(this, HtmlAttributeNames.Blocking, SupportedTokens.Blocking);

    /// <summary>Whether the element has the <c>disabled</c> attribute.</summary>
    public bool IsDisabled
    {
        get => HasAttribute(HtmlAttribute.Disabled);
        set => SetFlag(HtmlAttribute.Disabled, value);
    }

    /// <summary>
    /// The keyword in the <c>fetchpriority</c> attribute: <c>high</c>, <c>low</c> or <c>auto</c>.
    /// This is <c>auto</c> if the attribute is missing or has another value.
    /// </summary>
    public string FetchPriority
    {
        get => AttributeKeywords.FetchPriority.Find(GetAttribute(HtmlAttribute.Fetchpriority)) ?? "";
        set => SetAttribute(HtmlAttribute.Fetchpriority, value);
    }

    /// <summary>The <c>charset</c> attribute, or an empty string.</summary>
    public string CharacterEncoding
    {
        get => GetAttribute(HtmlAttribute.Charset) ?? "";
        set => SetAttribute(HtmlAttribute.Charset, value);
    }

    /// <summary>The <c>rev</c> attribute, or an empty string.</summary>
    public string ReverseRelation
    {
        get => GetAttribute(HtmlAttribute.Rev) ?? "";
        set => SetAttribute(HtmlAttribute.Rev, value);
    }

    /// <summary>The <c>target</c> attribute, or an empty string.</summary>
    public string Target
    {
        get => GetAttribute(HtmlAttribute.Target) ?? "";
        set => SetAttribute(HtmlAttribute.Target, value);
    }

    internal LinkElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
