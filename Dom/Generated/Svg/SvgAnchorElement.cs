// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>A link in an SVG image.</summary>
public sealed partial class SvgAnchorElement : SvgGraphicsElement
{
    /// <summary>The <c>target</c> attribute, or an empty string.</summary>
    public string Target
    {
        get => GetText("target");
        set => SetText("target", value);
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

    /// <summary>
    /// The text of the <c>href</c> or <c>xlink:href</c> attribute, or an empty string.
    /// </summary>
    public string Href
    {
        get => LinkText ?? "";
        set => ChangeLinkText(value);
    }

    /// <summary>The scheme, the host and the port of the URI.</summary>
    public string Origin => GetLinkPart(uri => uri.Origin);

    /// <summary>
    /// The scheme of the URI with a colon. For a missing URI, this is only a colon.
    /// </summary>
    public string Protocol
    {
        get => GetLinkProtocol();
        set => ChangeLink(uri => uri.Protocol = value);
    }

    /// <summary>The name of the user in the URI.</summary>
    public string UserName
    {
        get => GetLinkPart(uri => uri.UserName);
        set => ChangeLink(uri => uri.UserName = value);
    }

    /// <summary>The password in the URI.</summary>
    public string Password
    {
        get => GetLinkPart(uri => uri.Password);
        set => ChangeLink(uri => uri.Password = value);
    }

    /// <summary>
    /// The host in the URI with its port, if this is not the usual one of the scheme.
    /// </summary>
    public string Host
    {
        get => GetLinkPart(uri => uri.Host);
        set => ChangeLink(uri => uri.Host = value);
    }

    /// <summary>The host in the URI, but not the port.</summary>
    public string HostName
    {
        get => GetLinkPart(uri => uri.HostName);
        set => ChangeLink(uri => uri.HostName = value);
    }

    /// <summary>The port in the URI, or an empty string for the usual one of the scheme.</summary>
    public string Port
    {
        get => GetLinkPart(uri => uri.Port);
        set => ChangeLink(uri => uri.Port = value);
    }

    /// <summary>The path in the URI.</summary>
    public string PathName
    {
        get => GetLinkPart(uri => uri.PathName);
        set => ChangeLink(uri => uri.PathName = value);
    }

    /// <summary>The query of the URI with its question mark.</summary>
    public string Search
    {
        get => GetLinkPart(uri => uri.Search);
        set => ChangeLink(uri => uri.Search = value);
    }

    /// <summary>The place in the target document with its number sign.</summary>
    public string Hash
    {
        get => GetLinkPart(uri => uri.Hash);
        set => ChangeLink(uri => uri.Hash = value);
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

    internal SvgAnchorElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
