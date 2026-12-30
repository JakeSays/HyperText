using System;
using HyperText.Dom.Addresses;

namespace HyperText.Dom;

// What the links of HTML, SVG and MathML have in common.
public partial class Element
{
    private protected const string NewWindowName = "_blank";

    private const string ScriptScheme = "javascript";

    // The text of the address, or null for an element that is not a link.
    private protected virtual string? LinkText => GetAttribute(HtmlAttribute.Href);

    private protected virtual void ChangeLinkText(string text)
    {
        SetAttribute(HtmlAttribute.Href, text);
    }

    private protected string GetLinkPart(Func<WebAddress, string> getPart)
    {
        return FindLinkAddress() is { } address
            ? getPart(address)
            : "";
    }

    private protected string GetLinkProtocol()
    {
        return FindLinkAddress()?.Protocol ?? ":";
    }

    private protected void ChangeLink(Action<WebAddress> change)
    {
        if (FindLinkAddress() is { } address)
        {
            change(address);
            ChangeLinkText(address.Href);
        }
    }

    // Each call returns a new object, which the caller can change.
    private protected WebAddress? FindLinkAddress()
    {
        return LinkText is { } text
            ? Document.ResolveAddress(text)
            : null;
    }

    // The host opens the address. A script never runs.
    private protected void OpenLink(WebAddress address, string? target)
    {
        if (address.Scheme is not ScriptScheme)
        {
            Document.Host?.OpenLink(this, address, GetTarget(target));
        }
    }

    // The window for a link or a form: the one in the attribute, or the one that the "base" element chooses for all.
    private protected string GetTarget(string? ownTarget)
    {
        var target = ownTarget ?? Document.FindDefaultTarget() ?? "";

        // Browsers treat such a name as an attack: markup that lacks a quotation mark could contain other data.
        return target.Contains('<') && target.AsSpan().ContainsAny('\n', '\t')
            ? NewWindowName
            : target;
    }
}
