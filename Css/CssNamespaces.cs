using System;
using System.Collections.Generic;

namespace HyperText.Css;

// The namespaces that a style sheet declares with "@namespace". A selector uses them through their
// prefixes.
internal sealed class CssNamespaces
{
    private readonly Dictionary<string, string> _uris = new(StringComparer.Ordinal);

    // The namespace of type selectors that do not have a prefix. If it is null, they match elements
    // of every namespace.
    public string? Default { get; set; }

    // A later declaration of the same prefix replaces the earlier one.
    public void Add(string prefix, string uri)
    {
        _uris[prefix] = uri;
    }

    public string? Find(string prefix)
    {
        return _uris.GetValueOrDefault(prefix);
    }
}
