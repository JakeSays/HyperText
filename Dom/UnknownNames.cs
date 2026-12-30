using System;
using System.Collections.Generic;

namespace HyperText.Dom;

// Keeps one object for each unknown tag and attribute of a document, such as "o:p".
internal sealed class UnknownNames
{
    private readonly Dictionary<string, ElementName> _htmlElements = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ElementName> _svgElements = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ElementName> _mathMlElements = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AttributeName> _attributes = new(StringComparer.Ordinal);

    // The keys of these two consist of the namespace address and the qualified name.
    private readonly Dictionary<string, ElementName> _otherElements = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AttributeName> _otherAttributes = new(StringComparer.Ordinal);

    public ElementName GetElementName(MarkupNamespace markupNamespace, ReadOnlySpan<char> localName)
    {
        var elements = GetElements(markupNamespace);
        var lookup = elements.GetAlternateLookup<ReadOnlySpan<char>>();
        if (lookup.TryGetValue(localName, out var existing))
        {
            return existing;
        }

        var text = localName.ToString();
        var created = new ElementName(markupNamespace, text);
        elements.Add(text, created);
        return created;
    }

    public AttributeName GetAttributeName(ReadOnlySpan<char> localName)
    {
        var lookup = _attributes.GetAlternateLookup<ReadOnlySpan<char>>();
        if (lookup.TryGetValue(localName, out var existing))
        {
            return existing;
        }

        var text = localName.ToString();
        var created = new AttributeName(text);
        _attributes.Add(text, created);
        return created;
    }

    public ElementName GetElementName(QualifiedName name)
    {
        var key = GetKey(name);
        if (_otherElements.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var created = ElementName.Create(name);
        _otherElements.Add(key, created);
        return created;
    }

    public AttributeName GetAttributeName(QualifiedName name)
    {
        var key = GetKey(name);
        if (_otherAttributes.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var created = AttributeName.Create(name);
        _otherAttributes.Add(key, created);
        return created;
    }

    // A valid name does not contain a line feed.
    private static string GetKey(QualifiedName name)
    {
        return $"{name.NamespaceAddress}\n{name.Prefix}:{name.LocalName}";
    }

    private Dictionary<string, ElementName> GetElements(MarkupNamespace markupNamespace)
    {
        switch (markupNamespace)
        {
            case MarkupNamespace.Html:
                return _htmlElements;
            case MarkupNamespace.Svg:
                return _svgElements;
            case MarkupNamespace.MathMl:
                return _mathMlElements;
            default:
                throw new ArgumentOutOfRangeException(nameof(markupNamespace), markupNamespace, "Elements are in the HTML, SVG or MathML namespace.");
        }
    }
}
