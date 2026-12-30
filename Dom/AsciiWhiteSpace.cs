using System;
using System.Buffers;
using System.Collections.Generic;

namespace HyperText.Dom;

// The five characters that HTML treats as white space. A no-break space is not one of them.
internal static class AsciiWhiteSpace
{
    public static SearchValues<char> Characters { get; } = SearchValues.Create(" \t\n\f\r");

    public static bool Contains(char character)
    {
        return character is ' ' or '\t' or '\n' or '\f' or '\r';
    }

    public static string Trim(string text)
    {
        var start = text.AsSpan().IndexOfAnyExcept(Characters);
        return start < 0
            ? ""
            : text[start..(text.AsSpan().LastIndexOfAnyExcept(Characters) + 1)];
    }

    // Leaves one space between the words and nothing around them.
    public static string Collapse(string text)
    {
        var words = new List<string>();
        foreach (var range in text.AsSpan().SplitAny(Characters))
        {
            if (range.Start.Value != range.End.Value)
            {
                words.Add(text[range]);
            }
        }

        return string.Join(' ', words);
    }

    public static ReadOnlySpan<char> TrimStart(ReadOnlySpan<char> text)
    {
        var start = text.IndexOfAnyExcept(Characters);
        return start < 0
            ? []
            : text[start..];
    }
}
