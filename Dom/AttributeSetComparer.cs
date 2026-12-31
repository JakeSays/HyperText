using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace HyperText.Dom;

// Compares a set with attributes that are not in a set yet, so a repeated set is found before one
// is created. The names and the values of a document are shared objects, so their text does not
// matter. That is faster, above all for long values.
internal sealed class AttributeSetComparer : IEqualityComparer<AttributeSet>, IAlternateEqualityComparer<ReadOnlySpan<ElementAttribute>, AttributeSet>
{
    public bool Equals(AttributeSet? first, AttributeSet? second)
    {
        if (first is null || second is null)
        {
            return ReferenceEquals(first, second);
        }

        return Equals(first.Entries.AsSpan(), second);
    }

    public int GetHashCode(AttributeSet attributeSet)
    {
        return GetHashCode(attributeSet.Entries.AsSpan());
    }

    public bool Equals(ReadOnlySpan<ElementAttribute> entries, AttributeSet other)
    {
        if (entries.Length != other.Entries.Length)
        {
            return false;
        }

        for (var i = 0; i < entries.Length; i++)
        {
            var otherEntry = other.Entries[i];
            if (!ReferenceEquals(entries[i].Value, otherEntry.Value) || !ReferenceEquals(entries[i].Name, otherEntry.Name))
            {
                return false;
            }
        }

        return true;
    }

    public int GetHashCode(ReadOnlySpan<ElementAttribute> entries)
    {
        var hashCode = 0;
        foreach (var entry in entries)
        {
            var nameCode = RuntimeHelpers.GetHashCode(entry.Name);
            var valueCode = RuntimeHelpers.GetHashCode(entry.Value);
            hashCode = HashCode.Combine(hashCode, nameCode, valueCode);
        }

        return hashCode;
    }

    public AttributeSet Create(ReadOnlySpan<ElementAttribute> entries)
    {
        return new AttributeSet(entries.ToImmutableArray());
    }
}
