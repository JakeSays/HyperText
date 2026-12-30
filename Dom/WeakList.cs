using System;
using System.Collections.Generic;

namespace HyperText.Dom;

// Objects that a document has to update, but that live only as long as other code uses them.
internal sealed class WeakList<TItem>
    where TItem : class
{
    private readonly List<WeakReference<TItem>> _items = [];

    // Can include items that no longer exist.
    public bool IsEmpty => _items.Count == 0;

    public void Add(TItem item)
    {
        _items.Add(new WeakReference<TItem>(item));
    }

    public void Remove(TItem item)
    {
        _items.RemoveAll(reference => !reference.TryGetTarget(out var target) || target == item);
    }

    // The caller can add and remove items while it uses the result.
    public List<TItem> GetItems()
    {
        var items = new List<TItem>(_items.Count);
        foreach (var reference in _items)
        {
            if (reference.TryGetTarget(out var item))
            {
                items.Add(item);
            }
        }

        if (items.Count < _items.Count)
        {
            _items.RemoveAll(reference => !reference.TryGetTarget(out _));
        }

        return items;
    }
}
