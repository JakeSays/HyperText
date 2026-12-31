using System;
using System.Text;
using HyperText.Dom.Elements;
using HyperText.Dom.Uris;

namespace HyperText.Dom;

// Where the document comes from, which decides the meaning of its relative URIs.
public sealed partial class Document
{
    private const string BlankUri = "about:blank";

    private WebUri _uri = WebUri.Parse(BlankUri)!;

    // The result of the last search for a "base" element, and the number of changes at that time.
    private WebUri? _baseUri;
    private long _baseChangeCount;

    /// <summary>
    /// The URI that the document comes from, or <c>about:blank</c>. It only has an effect on the
    /// meaning of relative URIs, because the document does not load anything.
    /// </summary>
    /// <exception cref="ArgumentException">The new value is not an absolute URI.</exception>
    public string Uri
    {
        get => _uri.Href;
        set
        {
            _uri = WebUri.Parse(value) ?? throw new ArgumentException($"'{value}' is not an absolute URI.", nameof(value));
            _baseUri = null;
        }
    }

    /// <summary>
    /// The encoding that the markup had in its file. URIs in web pages with an old encoding depend
    /// on it.
    /// </summary>
    public Encoding Encoding { get; set; } = Encoding.UTF8;

    // Whether Hebrew text already has the order of the screen. Only this old encoding is like that,
    // and its variant with "-I" at the end is not.
    internal bool IsVisuallyOrdered => Encoding.WebName.Equals("ISO-8859-8", StringComparison.OrdinalIgnoreCase);

    // The result is null if the text is not a URI, or if it is relative and the document lacks a
    // URI.
    internal WebUri? ResolveUri(string text)
    {
        return WebUri.Parse(text, GetBaseUri(), Encoding);
    }

    // For the "base" element itself.
    internal WebUri? ResolveUriWithoutBaseElement(string text)
    {
        return WebUri.Parse(text, _uri, Encoding);
    }

    // The window that the first "base" element with a target chooses for all links and forms, or
    // null.
    internal string? FindDefaultTarget()
    {
        foreach (var node in Descendants)
        {
            if (node is BaseElement element && element.GetAttribute(HtmlAttribute.Target) is { } target)
            {
                return target;
            }
        }

        return null;
    }

    // The first "base" element with a URI counts, even if that is not valid.
    internal WebUri GetBaseUri()
    {
        if (_baseUri is not null && _baseChangeCount == ChangeCount)
        {
            return _baseUri;
        }

        _baseUri = _uri;
        _baseChangeCount = ChangeCount;
        foreach (var node in Descendants)
        {
            if (node is not BaseElement element || element.GetAttribute(HtmlAttribute.Href) is not { } text)
            {
                continue;
            }

            var uri = ResolveUriWithoutBaseElement(text);
            if (uri?.Scheme is not (null or "data" or "javascript"))
            {
                _baseUri = uri;
            }

            break;
        }

        return _baseUri;
    }
}
