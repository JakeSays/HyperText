using System;
using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Parsing;

// The prefixes that are declared at one place of an XML document. The empty prefix stands for the default namespace.
internal sealed class XmlNamespaces
{
    private const string XmlPrefix = "xml";
    private const int Missing = -1;

    private readonly List<Binding> _bindings = [];

    // The number of the last binding for each prefix and for each address.
    private readonly Dictionary<string, int> _prefixes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _addresses = new(StringComparer.Ordinal);

    // How many bindings there were in front of each open element.
    private readonly Stack<int> _elementStarts = new();

    public XmlNamespaces()
    {
        Bind(XmlPrefix, NamespaceAddresses.Xml);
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
            Restore(_addresses, binding.Address, binding.PreviousForAddress);
        }

        _bindings.RemoveRange(start, _bindings.Count - start);
    }

    public void Bind(string prefix, string address)
    {
        var previousForPrefix = _prefixes.GetValueOrDefault(prefix, Missing);
        var previousForAddress = _addresses.GetValueOrDefault(address, Missing);
        _prefixes[prefix] = _bindings.Count;
        _addresses[address] = _bindings.Count;
        _bindings.Add(new Binding(prefix, address, previousForPrefix, previousForAddress));
    }

    // The result is null if the prefix is not declared, and empty if the declaration ends the default namespace.
    public string? FindAddress(string prefix)
    {
        return _prefixes.TryGetValue(prefix, out var index)
            ? _bindings[index].Address
            : null;
    }

    // Finds the prefix that was declared last for a namespace, but prefers a certain one. The empty prefix does not count. The
    // result is null if there is none.
    public string? FindPrefix(string address, string? preferredPrefix)
    {
        if (!string.IsNullOrEmpty(preferredPrefix) && FindAddress(preferredPrefix) == address)
        {
            return preferredPrefix;
        }

        for (var i = _addresses.GetValueOrDefault(address, Missing); i != Missing; i = _bindings[i].PreviousForAddress)
        {
            // An element in between can use the same prefix for something else.
            var prefix = _bindings[i].Prefix;
            if (prefix is not "" && FindAddress(prefix) == address)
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

        public string Address { get; }

        // The numbers of the bindings that this one hides.
        public int PreviousForPrefix { get; }

        public int PreviousForAddress { get; }

        public Binding(string prefix, string address, int previousForPrefix, int previousForAddress)
        {
            Prefix = prefix;
            Address = address;
            PreviousForPrefix = previousForPrefix;
            PreviousForAddress = previousForAddress;
        }
    }
}
