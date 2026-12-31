using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Dom.Forms;

// A set of Unicode characters as sorted ranges. .NET's regular expressions see a character such as
// an emoji as two, so the text form of a set lists both halves.
internal sealed class CodePointSet
{
    private const int LastCodePoint = 0x10FFFF;
    private const int FirstSupplementary = 0x10000;
    private const int LowSurrogateCount = 0x400;
    private const int FirstHighSurrogate = 0xD800;
    private const int FirstLowSurrogate = 0xDC00;
    private const int LastLowSurrogate = 0xDFFF;

    // Sorted. The ranges never overlap, and there is a gap between any two of them.
    private readonly List<KeyValuePair<int, int>> _ranges = [];

    public static CodePointSet Digits { get; } = Create('0', '9');

    public static CodePointSet WordCharacters { get; } = Create('0', '9', 'A', 'Z', 'a', 'z', '_', '_');

    // The white space of JavaScript, which includes all kinds of line breaks.
    public static CodePointSet WhiteSpace { get; } = Create(
        '\t', '\r', ' ', ' ', '\u00A0', '\u00A0', '\u1680', '\u1680', '\u2000', '\u200A',
        '\u2028', '\u2029', '\u202F', '\u202F', '\u205F', '\u205F', '\u3000', '\u3000', '\uFEFF', '\uFEFF');

    public static CodePointSet LineBreaks { get; } = Create('\n', '\n', '\r', '\r', '\u2028', '\u2029');

    public static CodePointSet Everything { get; } = Create(0, LastCodePoint);

    public CodePointSet()
    {
    }

    private CodePointSet(IEnumerable<KeyValuePair<int, int>> sortedRanges)
    {
        foreach (var range in sortedRanges)
        {
            if (_ranges.Count > 0 && range.Key <= _ranges[^1].Value + 1)
            {
                _ranges[^1] = new KeyValuePair<int, int>(_ranges[^1].Key, int.Max(_ranges[^1].Value, range.Value));
            }
            else
            {
                _ranges.Add(range);
            }
        }
    }

    // Each pair of numbers is the first and the last character of a range.
    public static CodePointSet Create(params ReadOnlySpan<int> limits)
    {
        var ranges = new List<KeyValuePair<int, int>>();
        for (var i = 0; i < limits.Length; i += 2)
        {
            ranges.Add(new KeyValuePair<int, int>(limits[i], limits[i + 1]));
        }

        return new CodePointSet(ranges);
    }

    // All characters with one of the general categories of the Unicode standard.
    public static CodePointSet CreateFromCategories(params ReadOnlySpan<UnicodeCategory> categories)
    {
        var ranges = new List<KeyValuePair<int, int>>();
        for (var i = 0; i <= LastCodePoint; i++)
        {
            if (categories.Contains(CharUnicodeInfo.GetUnicodeCategory(i)))
            {
                ranges.Add(new KeyValuePair<int, int>(i, i));
            }
        }

        return new CodePointSet(ranges);
    }

    public CodePointSet Unite(CodePointSet other)
    {
        List<KeyValuePair<int, int>> ranges = [.. _ranges, .. other._ranges];
        ranges.Sort((first, second) => first.Key.CompareTo(second.Key));
        return new CodePointSet(ranges);
    }

    public CodePointSet Invert()
    {
        var ranges = new List<KeyValuePair<int, int>>();
        var start = 0;
        foreach (var range in _ranges)
        {
            if (range.Key > start)
            {
                ranges.Add(new KeyValuePair<int, int>(start, range.Key - 1));
            }

            start = range.Value + 1;
        }

        if (start <= LastCodePoint)
        {
            ranges.Add(new KeyValuePair<int, int>(start, LastCodePoint));
        }

        return new CodePointSet(ranges);
    }

    public CodePointSet Intersect(CodePointSet other)
    {
        return Invert().Unite(other.Invert()).Invert();
    }

    public CodePointSet Subtract(CodePointSet other)
    {
        return Invert().Unite(other).Invert();
    }

    // Adds a group that matches exactly one character of the set.
    public void AppendPattern(StringBuilder output)
    {
        var singles = new StringBuilder();
        var pairs = new StringBuilder();
        foreach (var range in _ranges)
        {
            if (range.Key < FirstSupplementary)
            {
                AppendRange(singles, range.Key, int.Min(range.Value, FirstSupplementary - 1));
            }

            if (range.Value >= FirstSupplementary)
            {
                AppendPairs(pairs, int.Max(range.Key, FirstSupplementary) - FirstSupplementary, range.Value - FirstSupplementary);
            }
        }

        // The pairs come first, because the set can also contain one half of a pair.
        output.Append("(?:").Append(pairs);
        if (singles.Length > 0)
        {
            output.Append('[').Append(singles).Append(']');
        }
        else if (pairs.Length > 0)
        {
            output.Length--;
        }
        else
        {
            // Nothing matches the empty set.
            output.Append("(?!)");
        }

        output.Append(')');
    }

    // The numbers count from the first character that needs two halves.
    private static void AppendPairs(StringBuilder output, int first, int last)
    {
        while (first <= last)
        {
            var high = first / LowSurrogateCount;
            var lastHigh = last / LowSurrogateCount;
            var firstLow = first % LowSurrogateCount;
            var isWholeBlock = firstLow == 0 && lastHigh > high;
            var endHigh = isWholeBlock
                ? lastHigh - 1
                : high;
            var endLow = lastHigh > high
                ? LowSurrogateCount - 1
                : last % LowSurrogateCount;
            output.Append('[');
            AppendRange(output, FirstHighSurrogate + high, FirstHighSurrogate + endHigh);
            output.Append("][");
            AppendRange(output, FirstLowSurrogate + firstLow, int.Min(FirstLowSurrogate + endLow, LastLowSurrogate));
            output.Append("]|");
            first = (endHigh * LowSurrogateCount) + endLow + 1;
        }
    }

    private static void AppendRange(StringBuilder output, int first, int last)
    {
        output.Append(CultureInfo.InvariantCulture, $"\\u{first:X4}");
        if (last > first)
        {
            output.Append(CultureInfo.InvariantCulture, $"-\\u{last:X4}");
        }
    }
}
