using System;
using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Parsing;

// The prefixes that are declared at one place of an XML document. The empty prefix stands for the
// default namespace.
internal sealed class XmlNamespaces
{
    private const string XmlPrefix = "xml";
    private const int Missing = -1;

    private readonly List<Binding> _bindings = [];

    // The number of the last binding for each prefix and for each URI.
    private readonly Dictionary<string, int> _prefixes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _uris = new(StringComparer.Ordinal);

    // How many bindings there were in front of each open element.
    private readonly Stack<int> _elementStarts = new();

    public XmlNamespaces()
    {
        Bind(XmlPrefix, NamespaceUris.Xml);
    }

    public void BeginElement()
    {
        _elementStarts.Push(_bindings.Count);
    }

    // The bindings of the element disappear, and the ones before them count again.
    public void EndElement()
    {
        var start = _elementStarts.Pop();
        for (var i = _bindings.Count; i > start; i--)
        {
            var binding = _bindings[i - 1];
            Restore(_prefixes, binding.Prefix, binding.PreviousForPrefix);
            Restore(_uris, binding.Uri, binding.PreviousForUri);
        }

        _bindings.RemoveRange(start, _bindings.Count - start);
    }

    public void Bind(string prefix, string uri)
    {
        var previousForPrefix = _prefixes.GetValueOrDefault(prefix, Missing);
        var previousForUri = _uris.GetValueOrDefault(uri, Missing);
        _prefixes[prefix] = _bindings.Count;
        _uris[uri] = _bindings.Count;
        _bindings.Add(new Binding(prefix, uri, previousForPrefix, previousForUri));
    }

    // The result is null if the prefix is not declared, and empty if the declaration ends the
    // default namespace.
    public string? FindUri(string prefix)
    {
        return _prefixes.TryGetValue(prefix, out var index)
            ? _bindings[index].Uri
            : null;
    }

    // Finds the prefix that was declared last for a namespace, but prefers a certain one. The empty
    // prefix does not count. The result is null if there is none.
    public string? FindPrefix(string uri, string? preferredPrefix)
    {
        if (!string.IsNullOrEmpty(preferredPrefix) && FindUri(preferredPrefix) == uri)
        {
            return preferredPrefix;
        }

        for (var i = _uris.GetValueOrDefault(uri, Missing); i != Missing; i = _bindings[i].PreviousForUri)
        {
            // An element in between can use the same prefix for something else.
            var prefix = _bindings[i].Prefix;
            if (prefix is not "" && FindUri(prefix) == uri)
            {
                return prefix;
            }
        }

        return null;
    }

    private static void Restore(Dictionary<string, int> indexes, string key, int previous)
    {
        if (previous == Missing)
        {
            indexes.Remove(key);
        }
        else
        {
            indexes[key] = previous;
        }
    }

    private readonly struct Binding
    {
        public string Prefix { get; }

        public string Uri { get; }

        // The numbers of the bindings that this one hides.
        public int PreviousForPrefix { get; }

        public int PreviousForUri { get; }

        public Binding(string prefix, string uri, int previousForPrefix, int previousForUri)
        {
            Prefix = prefix;
            Uri = uri;
            PreviousForPrefix = previousForPrefix;
            PreviousForUri = previousForUri;
        }
    }
}
