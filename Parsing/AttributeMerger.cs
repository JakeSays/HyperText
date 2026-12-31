using System.Collections.Generic;
using System.Runtime.InteropServices;
using HyperText.Dom;

namespace HyperText.Parsing;

// Collects the attributes that repeated <html> or <body> tags add to an element. The first value of
// each attribute stays. The element changes only once, at the end, because hostile markup can
// repeat the tag thousands of times.
internal sealed class AttributeMerger
{
    private readonly List<ElementAttribute> _entries;
    private readonly HashSet<AttributeName> _names = [];

    public Element Element { get; }

    public AttributeMerger(Element element)
    {
        Element = element;
        _entries = new List<ElementAttribute>(element.Attributes.Entries);
        foreach (var entry in _entries)
        {
            _names.Add(entry.Name);
        }
    }

    public void Add(AttributeSet attributes)
    {
        foreach (var entry in attributes.Entries)
        {
            if (_names.Add(entry.Name))
            {
                _entries.Add(entry);
            }
        }
    }

    public void Finish()
    {
        var attributes = Element.Document.GetSharedAttributes(CollectionsMarshal.AsSpan(_entries));

        // This attribute only counts in the tag that creates the element.
        if (attributes.GetValue(HtmlAttribute.Is) is not null && Element.GetAttribute(HtmlAttribute.Is) is null)
        {
            Element.IsValue = null;
        }

        Element.Attributes = attributes;
    }
}
