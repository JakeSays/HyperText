using System;
using HyperText.Dom.Uris;

namespace HyperText.Dom;

// What the links of HTML, SVG and MathML have in common.
public partial class Element
{
    private protected const string NewWindowName = "_blank";

    private const string ScriptScheme = "javascript";

    // The text of the URI, or null for an element that is not a link.
    private protected virtual string? LinkText => GetAttribute(HtmlAttribute.Href);

    private protected virtual void ChangeLinkText(string text)
    {
        SetAttribute(HtmlAttribute.Href, text);
    }

    private protected string GetLinkPart(Func<WebUri, string> getPart)
    {
        return FindLinkUri() is { } uri
            ? getPart(uri)
            : "";
    }

    private protected string GetLinkProtocol()
    {
        return FindLinkUri()?.Protocol ?? ":";
    }

    private protected void ChangeLink(Action<WebUri> change)
    {
        if (FindLinkUri() is { } uri)
        {
            change(uri);
            ChangeLinkText(uri.Href);
        }
    }

    // Each call returns a new object, which the caller can change.
    private protected WebUri? FindLinkUri()
    {
        return LinkText is { } text
            ? Document.ResolveUri(text)
            : null;
    }

    // The host opens the URI. A script never runs.
    private protected void OpenLink(WebUri uri, string? target)
    {
        if (uri.Scheme is not ScriptScheme)
        {
            Document.Host?.OpenLink(this, uri, GetTarget(target));
        }
    }

    // The window for a link or a form: the one in the attribute, or the one that the "base" element
    // chooses for all.
    private protected string GetTarget(string? ownTarget)
    {
        var target = ownTarget ?? Document.FindDefaultTarget() ?? "";

        // Browsers treat such a name as an attack: markup that lacks a quotation mark could contain
        // other data.
        return target.Contains('<') && target.AsSpan().ContainsAny('\n', '\t')
            ? NewWindowName
            : target;
    }
}
