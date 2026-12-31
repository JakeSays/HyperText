using System;
using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

// The texts for the values of an enum, in the same order. Uppercase and lowercase letters are
// different in SVG.
internal sealed class SvgKeywordSet<TValue>
    where TValue : struct, Enum
{
    private readonly ImmutableArray<TValue> _values = [.. Enum.GetValues<TValue>()];
    private readonly ImmutableArray<string> _keywords;

    public SvgKeywordSet(params ReadOnlySpan<string> keywords)
    {
        _keywords = [.. keywords];
    }

    public TValue? Find(string? keyword)
    {
        var index = keyword is null
            ? -1
            : _keywords.IndexOf(keyword);
        return index < 0
            ? null
            : _values[index];
    }

    public string GetKeyword(TValue value)
    {
        var index = _values.IndexOf(value);
        return index < 0
            ? throw new ArgumentOutOfRangeException(nameof(value), value, "The value is not defined.")
            : _keywords[index];
    }
}
