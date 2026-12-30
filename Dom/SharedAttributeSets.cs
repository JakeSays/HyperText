using System;
using System.Collections.Generic;

namespace HyperText.Dom;

// Keeps one object for each different set of attributes in a document.
internal sealed class SharedAttributeSets
{
    private readonly HashSet<AttributeSet> _sets;
    private readonly HashSet<AttributeSet>.AlternateLookup<ReadOnlySpan<ElementAttribute>> _lookup;

    public SharedAttributeSets()
    {
        var comparer = new AttributeSetComparer();
        _sets = new HashSet<AttributeSet>(comparer);
        _lookup = _sets.GetAlternateLookup<ReadOnlySpan<ElementAttribute>>();
    }

    public AttributeSet GetSharedSet(ReadOnlySpan<ElementAttribute> entries)
    {
        if (entries.IsEmpty)
        {
            return AttributeSet.Empty;
        }

        if (!IsShared(entries))
        {
            return new AttributeSet([.. entries]);
        }

        if (_lookup.TryGetValue(entries, out var existing))
        {
            return existing;
        }

        var created = new AttributeSet([.. entries]);
        _sets.Add(created);
        return created;
    }

    // A longer value is not a shared string, so the comparer never finds a set that contains one.
    private static bool IsShared(ReadOnlySpan<ElementAttribute> entries)
    {
        foreach (var entry in entries)
        {
            if (entry.Value.Length > SharedStrings.MaximumSharedLength)
            {
                return false;
            }
        }

        return true;
    }
}
