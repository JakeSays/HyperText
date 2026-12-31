// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A script, which never runs, or a block of data.</summary>
public sealed partial class ScriptElement : HtmlElement
{
    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    /// <summary>Whether the element has the <c>nomodule</c> attribute.</summary>
    public bool IsForOldBrowsers
    {
        get => HasAttribute(HtmlAttribute.Nomodule);
        set => SetFlag(HtmlAttribute.Nomodule, value);
    }

    /// <summary>Whether the element has the <c>defer</c> attribute.</summary>
    public bool IsDeferred
    {
        get => HasAttribute(HtmlAttribute.Defer);
        set => SetFlag(HtmlAttribute.Defer, value);
    }

    /// <summary>A live view of the words in the <c>blocking</c> attribute.</summary>
    public TokenList Blocking => new(this, HtmlAttributeNames.Blocking, SupportedTokens.Blocking);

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

    /// <summary>The <c>integrity</c> attribute, or an empty string.</summary>
    public string Integrity
    {
        get => GetAttribute(HtmlAttribute.Integrity) ?? "";
        set => SetAttribute(HtmlAttribute.Integrity, value);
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

    /// <summary>The <c>event</c> attribute, or an empty string.</summary>
    public string EventName
    {
        get => GetAttribute(HtmlAttribute.Event) ?? "";
        set => SetAttribute(HtmlAttribute.Event, value);
    }

    /// <summary>The <c>for</c> attribute, or an empty string.</summary>
    public string For
    {
        get => GetAttribute(HtmlAttribute.For) ?? "";
        set => SetAttribute(HtmlAttribute.For, value);
    }

    internal ScriptElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
