using System;
using System.Collections.Generic;

namespace HyperText.Dom;

// Keeps one string for each different text in a document. Attribute values and white space repeat a
// lot in email.
internal sealed class SharedStrings
{
    // A longer text is rarely repeated, and hashing it costs more than sharing saves.
    public const int MaximumSharedLength = 1024;

    private readonly HashSet<string> _strings;
    private readonly HashSet<string>.AlternateLookup<ReadOnlySpan<char>> _lookup;

    public SharedStrings()
    {
        _strings = new HashSet<string>(StringComparer.Ordinal);
        _lookup = _strings.GetAlternateLookup<ReadOnlySpan<char>>();
    }

    public string GetSharedString(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty)
        {
            return "";
        }

        if (text.Length > MaximumSharedLength)
        {
            return text.ToString();
        }

        if (_lookup.TryGetValue(text, out var existing))
        {
            return existing;
        }

        var created = text.ToString();
        _strings.Add(created);
        return created;
    }
}
