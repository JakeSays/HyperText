using System;
using System.Collections.Generic;

namespace HyperText.Dom;

// Finds elements by their id faster than a search through the tree. The first search in a document or a shadow tree creates
// the index, and every later change updates it.
internal sealed class ElementIdIndex
{
    private readonly ContainerNode _scope;
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    public ElementIdIndex(ContainerNode scope)
    {
        _scope = scope;
        AddSubtree(scope);
    }

    public Element? Find(string id)
    {
        if (!_entries.TryGetValue(id, out var entry))
        {
            return null;
        }

        entry.First ??= _scope.FindDescendantById(id);
        return entry.First;
    }

    public void AddSubtree(Node root)
    {
        for (var node = root; node is not null; node = node.GetNext(root))
        {
            if (node is Element { Attributes.Id: { } id } element)
            {
                Add(element, id);
            }
        }
    }

    public void RemoveSubtree(Node root)
    {
        for (var node = root; node is not null; node = node.GetNext(root))
        {
            if (node is Element { Attributes.Id: { } id } element)
            {
                Remove(element, id);
            }
        }
    }

    public void ChangeId(Element element, string? oldId, string? newId)
    {
        if (oldId is not null)
        {
            Remove(element, oldId);
        }

        if (newId is not null)
        {
            Add(element, newId);
        }
    }

    private void Add(Element element, string id)
    {
        if (!_entries.TryGetValue(id, out var entry))
        {
            entry = new Entry();
            _entries.Add(id, entry);
        }

        entry.Count++;
        entry.First = entry.Count == 1
            ? element
            : null;
    }

    private void Remove(Element element, string id)
    {
        var entry = _entries[id];
        entry.Count--;
        if (entry.Count == 0)
        {
            _entries.Remove(id);
        }
        else if (entry.First == element)
        {
            entry.First = null;
        }
    }

    // Several elements can have the same id, although this is an error. The first one in the tree counts. It is null if
    // the next search has to find out which one that is.
    private sealed class Entry
    {
        public int Count { get; set; }

        public Element? First { get; set; }
    }
}
