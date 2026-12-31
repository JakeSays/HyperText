using System;
using System.Buffers;

namespace HyperText.Editing.Typing;

// Finds the address in the last word of a text, for example "www.a.example" in "see
// (www.a.example)". A word can have any length, so this only goes through it a fixed number of
// times.
internal static class AddressFinder
{
    private const char MailMark = '@';
    private const char Dot = '.';
    private const char Hyphen = '-';
    private const string WebPrefix = "www.";
    private const string OpeningBrackets = "([{";
    private const string ClosingBrackets = ")]}";

    private static readonly string[] Prefixes = ["https://", "http://", "ftp://", "mailto:", WebPrefix];

    // They can be a part of an address, but not its last character.
    private static readonly SearchValues<char> Punctuation = SearchValues.Create(".,;:!?'");

    // They are never a part of an address, but often around it.
    private static readonly SearchValues<char> Borders = SearchValues.Create("\"<>");

    private static readonly SearchValues<char> EndCharacters = SearchValues.Create(".,;:!?'\"<>)]}");

    public static bool Find(string text, out int start, out int end)
    {
        start = FindWordStart(text);
        var word = text.AsSpan(start);
        var content = word[..(word.LastIndexOfAnyExcept(EndCharacters) + 1)];
        var border = content.LastIndexOfAny(Borders) + 1;
        start += border;
        word = word[border..];
        if (word.IndexOfAny(Borders) is >= 0 and var length)
        {
            word = word[..length];
        }

        var address = FindWebAddress(word) ?? FindMailAddress(word) ?? new Range(0, 0);
        end = start + address.End.Value;
        start += address.Start.Value;
        return end > start;
    }

    private static int FindWordStart(string text)
    {
        var start = text.Length;
        while (start > 0 && !char.IsWhiteSpace(text[start - 1]))
        {
            start--;
        }

        return start;
    }

    private static Range? FindWebAddress(ReadOnlySpan<char> word)
    {
        var start = word.Length;
        var usedPrefix = "";
        foreach (var prefix in Prefixes)
        {
            var index = word.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (index >= 0 && index < start && (index == 0 || !char.IsLetterOrDigit(word[index - 1])))
            {
                start = index;
                usedPrefix = prefix;
            }
        }

        var address = word[start..];
        address = address[..FindLength(address)];
        if (address.Length <= usedPrefix.Length)
        {
            return null;
        }

        // The name of a web page has at least two more parts.
        var isComplete = usedPrefix != WebPrefix || address[(usedPrefix.Length + 1)..].Contains(Dot);
        return isComplete
            ? new Range(start, start + address.Length)
            : null;
    }

    // Finds the punctuation at the end, which is not a part of the length. A bracket belongs to the
    // address if its other half does.
    private static int FindLength(ReadOnlySpan<char> address)
    {
        Span<int> surplus = stackalloc int[ClosingBrackets.Length];
        for (var i = 0; i < ClosingBrackets.Length; i++)
        {
            surplus[i] = address.Count(ClosingBrackets[i]) - address.Count(OpeningBrackets[i]);
        }

        var length = address.Length;
        while (length > 0)
        {
            var last = address[length - 1];
            var bracket = ClosingBrackets.IndexOf(last);
            if (bracket >= 0 && surplus[bracket] > 0)
            {
                surplus[bracket]--;
            }
            else if (!Punctuation.Contains(last))
            {
                break;
            }

            length--;
        }

        return length;
    }

    private static Range? FindMailAddress(ReadOnlySpan<char> word)
    {
        var mark = word.LastIndexOf(MailMark);
        var start = mark;
        while (start > 0 && (char.IsLetterOrDigit(word[start - 1]) || word[start - 1] is Dot or '_' or '+' or Hyphen))
        {
            start--;
        }

        if (start == mark)
        {
            return null;
        }

        var end = mark + 1;
        while (end < word.Length && (char.IsLetterOrDigit(word[end]) || word[end] is Dot or Hyphen))
        {
            end++;
        }

        var isComplete = end == word.Length || EndCharacters.Contains(word[end]);
        var domain = word[(mark + 1)..end].TrimEnd(Dot);
        return isComplete && IsDomain(domain)
            ? new Range(start, mark + 1 + domain.Length)
            : null;
    }

    private static bool IsDomain(ReadOnlySpan<char> text)
    {
        const string EmptyPart = "..";
        return text.Contains(Dot) && text[0] != Dot && !text.Contains(EmptyPart, StringComparison.Ordinal);
    }
}
