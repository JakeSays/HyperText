// CodeGenerator produced this file from mathml-core.idl and ElementClasses.txt. Change them and run
// the tool again.

namespace HyperText.Dom.MathMl;

/// <summary>A link in a formula.</summary>
public sealed partial class MathMlAnchorElement : MathMlElement
{
    /// <summary>The <c>target</c> attribute, or an empty string.</summary>
    public string Target
    {
        get => GetAttribute(HtmlAttribute.Target) ?? "";
        set => SetAttribute(HtmlAttribute.Target, value);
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

    internal MathMlAnchorElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
