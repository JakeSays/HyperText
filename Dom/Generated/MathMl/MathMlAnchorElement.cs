// CodeGenerator produced this file from mathml-core.idl and ElementClasses.txt. Change them and run the tool again.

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

    /// <summary>The scheme, the host and the port of the address.</summary>
    public string Origin => GetLinkPart(address => address.Origin);

    /// <summary>The scheme of the address with a colon. For a missing address, this is only a colon.</summary>
    public string Protocol
    {
        get => GetLinkProtocol();
        set => ChangeLink(address => address.Protocol = value);
    }

    /// <summary>The name of the user in the address.</summary>
    public string UserName
    {
        get => GetLinkPart(address => address.UserName);
        set => ChangeLink(address => address.UserName = value);
    }

    /// <summary>The password in the address.</summary>
    public string Password
    {
        get => GetLinkPart(address => address.Password);
        set => ChangeLink(address => address.Password = value);
    }

    /// <summary>The host in the address with its port, if this is not the usual one of the scheme.</summary>
    public string Host
    {
        get => GetLinkPart(address => address.Host);
        set => ChangeLink(address => address.Host = value);
    }

    /// <summary>The host in the address, but not the port.</summary>
    public string HostName
    {
        get => GetLinkPart(address => address.HostName);
        set => ChangeLink(address => address.HostName = value);
    }

    /// <summary>The port in the address, or an empty string for the usual one of the scheme.</summary>
    public string Port
    {
        get => GetLinkPart(address => address.Port);
        set => ChangeLink(address => address.Port = value);
    }

    /// <summary>The path in the address.</summary>
    public string PathName
    {
        get => GetLinkPart(address => address.PathName);
        set => ChangeLink(address => address.PathName = value);
    }

    /// <summary>The query of the address with its question mark.</summary>
    public string Search
    {
        get => GetLinkPart(address => address.Search);
        set => ChangeLink(address => address.Search = value);
    }

    /// <summary>The place in the target document with its number sign.</summary>
    public string Hash
    {
        get => GetLinkPart(address => address.Hash);
        set => ChangeLink(address => address.Hash = value);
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
