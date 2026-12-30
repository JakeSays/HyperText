using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Painting.Fonts;

// The characters that a font of a style sheet is for
internal sealed class CharacterSet
{
    // The first characters of all ranges, and the last ones. The ranges are sorted and do not overlap.
    private readonly ImmutableArray<int> _starts;
    private readonly ImmutableArray<int> _ends;

    private CharacterSet(ImmutableArray<int> starts, ImmutableArray<int> ends)
    {
        _starts = starts;
        _ends = ends;
    }

    // The result is null if the value does not limit the characters.
    public static CharacterSet? Create(CssValue? value)
    {
        if (value is not CssListValue list)
        {
            return null;
        }

        var ranges = new List<CssUnicodeRangeValue>();
        foreach (var item in list.Values)
        {
            if (item is CssUnicodeRangeValue range)
            {
                ranges.Add(range);
            }
        }

        ranges.Sort(static (first, second) => first.First.CompareTo(second.First));
        var starts = ImmutableArray.CreateBuilder<int>();
        var ends = ImmutableArray.CreateBuilder<int>();
        foreach (var range in ranges)
        {
            if (ends.Count > 0 && range.First <= ends[^1] + 1)
            {
                ends[^1] = Math.Max(ends[^1], range.Last);
            }
            else
            {
                starts.Add(range.First);
                ends.Add(range.Last);
            }
        }

        return new CharacterSet(starts.DrainToImmutable(), ends.DrainToImmutable());
    }

    public bool Contains(int character)
    {
        var index = _starts.BinarySearch(character);
        if (index >= 0)
        {
            return true;
        }

        // The search returns the complement of the place where the character would be.
        var next = ~index;
        return next > 0 && character <= _ends[next - 1];
    }
}
