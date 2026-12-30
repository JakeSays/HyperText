using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Style.Images;

namespace HyperText.Editing.Cleaning;

// Copies the attributes that have a meaning in another message, and leaves out everything that could run a script. The attribute "style"
// is not among them, because the copy gets a new one.
internal static class AttributeCleaner
{
    private const string EventPrefix = "on";

    // A draft of the editor keeps the classes that mark its parts.
    public static void Copy(Element source, Element target, bool isDraft)
    {
        // The copy of an anchor that is not a link is another element.
        var isPlace = source is AnchorElement && target is not AnchorElement;
        foreach (var attribute in source.Attributes.Entries)
        {
            var name = attribute.Name;
            if (name.LocalName.StartsWith(EventPrefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            switch (name.Attribute)
            {
                // The editor and the program of the reader decide about these.
                case HtmlAttribute.Style:
                case HtmlAttribute.Autofocus:
                case HtmlAttribute.Contenteditable:
                case HtmlAttribute.Nonce:
                case HtmlAttribute.Slot:
                case HtmlAttribute.Srcdoc:

                // Images have an own rule for these two.
                case HtmlAttribute.Srcset:
                case HtmlAttribute.Sizes:

                // The browser would report every click.
                case HtmlAttribute.Ping:
                    break;
                case HtmlAttribute.Target when isPlace:
                case HtmlAttribute.Rel when isPlace:
                    break;
                case HtmlAttribute.Name when isPlace:
                    // Links to a place in the message find every element by its identifier, but only anchors by their name.
                    if (!source.HasAttribute(HtmlAttribute.Id))
                    {
                        target.SetAttribute(HtmlAttribute.Id, attribute.Value);
                    }

                    break;
                case HtmlAttribute.Class when !isDraft:
                    if (RemoveOwnClasses(attribute.Value) is { } classes)
                    {
                        target.SetAttribute(name, classes);
                    }

                    break;
                case HtmlAttribute.Action:
                case HtmlAttribute.Background:
                case HtmlAttribute.Cite:
                case HtmlAttribute.Data when source is ObjectElement:
                case HtmlAttribute.Formaction:
                case HtmlAttribute.Href:
                case HtmlAttribute.Longdesc:
                case HtmlAttribute.Poster:
                case HtmlAttribute.Src:
                    if (CompleteAddress(source.Document, attribute.Value) is { } address)
                    {
                        target.SetAttribute(name, address);
                    }

                    break;
                default:
                    target.SetAttribute(name, attribute.Value);
                    break;
            }
        }
    }

    // Copies the attributes with several versions of a picture, for a copy that keeps all of them.
    public static void CopySources(Element source, Element target)
    {
        const string Separator = ", ";
        if (source is not (ImageElement or SourceElement) || source.GetAttribute(HtmlAttribute.Srcset) is not { } text)
        {
            return;
        }

        var candidates = new List<string>();
        foreach (var candidate in SourceSetParser.Parse(text))
        {
            if (CompleteAddress(source.Document, candidate.Address) is not { } address || address.Contains(' '))
            {
                continue;
            }

            var size = candidate.Width is { } width
                ? $"{width}w"
                : string.Create(CultureInfo.InvariantCulture, $"{candidate.Density}x");
            candidates.Add($"{address} {size}");
        }

        if (candidates.Count > 0)
        {
            target.SetAttribute(HtmlAttribute.Srcset, string.Join(Separator, candidates));
        }

        if (source.GetAttribute(HtmlAttribute.Sizes) is { } sizes)
        {
            target.SetAttribute(HtmlAttribute.Sizes, sizes);
        }
    }

    // Whether an anchor is a link. One that does not lead anywhere still prevents links in its content.
    public static bool HasAddress(AnchorElement link)
    {
        return link.GetAttribute(HtmlAttribute.Href) is { } address && CompleteAddress(link.Document, address) is not null;
    }

    // An address that does not need the original message, or null if it is a script.
    public static string? CompleteAddress(Document document, string address)
    {
        const char FragmentStart = '#';
        const string ScriptProtocol = "javascript:";
        const string OldScriptProtocol = "vbscript:";
        if (address.TrimStart().StartsWith(FragmentStart))
        {
            // A place in the message, which moves along
            return address;
        }

        if (document.ResolveAddress(address) is not { } resolvedAddress)
        {
            return address;
        }

        return resolvedAddress.Protocol is ScriptProtocol or OldScriptProtocol
            ? null
            : resolvedAddress.Href;
    }

    // An original from this editor can contain a quote and a signature of its own. Only those of the new message may be found by their
    // classes. The result is null if nothing is left.
    private static string? RemoveOwnClasses(string text)
    {
        if (!text.Contains(DocumentParts.QuoteClass, StringComparison.Ordinal) && !text.Contains(DocumentParts.SignatureClass, StringComparison.Ordinal))
        {
            return text;
        }

        var classes = new List<string>(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        classes.RemoveAll(static name => name is DocumentParts.QuoteClass or DocumentParts.SignatureClass);
        return classes.Count == 0
            ? null
            : string.Join(' ', classes);
    }
}
