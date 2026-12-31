using System;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Dom.XPath;

// The functions for text. By the standard, a character is a whole code point and not half of a
// surrogate pair.
internal static class XPathText
{
    public static int CountCharacters(string text)
    {
        var count = text.Length;
        for (var i = 1; i < text.Length; i++)
        {
            if (char.IsSurrogatePair(text[i - 1], text[i]))
            {
                count--;
            }
        }

        return count;
    }

    // Leaves one space between the words and nothing around them. Only the white space of XML
    // counts.
    public static string NormalizeSpace(string text)
    {
        var words = text.Split([' ', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words);
    }

    public static string GetPartBefore(string text, string separator)
    {
        var index = text.IndexOf(separator, StringComparison.Ordinal);
        return index < 0
            ? ""
            : text[..index];
    }

    public static string GetPartAfter(string text, string separator)
    {
        var index = text.IndexOf(separator, StringComparison.Ordinal);
        return index < 0
            ? ""
            : text[(index + separator.Length)..];
    }

    // The first character has the position 1. Both numbers can be infinite, negative or not a
    // number, and the end is the rounded start plus the rounded length.
    public static string GetSubstring(string text, double start, double length)
    {
        var first = XPathNumbers.Round(start);
        var end = first + XPathNumbers.Round(length);

        // This is also true if one of them is not a number.
        if (!(first < end))
        {
            return "";
        }

        var output = new StringBuilder();
        var position = 1;
        for (var i = 0; i < text.Length && position < end; position++)
        {
            var isPair = i + 1 < text.Length && char.IsSurrogatePair(text[i], text[i + 1]);
            var characterLength = isPair
                ? 2
                : 1;
            if (position >= first)
            {
                output.Append(text, i, characterLength);
            }

            i += characterLength;
        }

        return output.ToString();
    }

    // Replaces each character by the one at the same position of the other list. If that list is
    // shorter, the character disappears.
    public static string Translate(string text, string characters, string replacements)
    {
        var replacementTable = new Dictionary<Rune, Rune?>();
        var replacementEnumerator = replacements.EnumerateRunes();
        foreach (var character in characters.EnumerateRunes())
        {
            Rune? replacement = replacementEnumerator.MoveNext()
                ? replacementEnumerator.Current
                : null;

            // Only the first occurrence counts.
            replacementTable.TryAdd(character, replacement);
        }

        var output = new StringBuilder(text.Length);
        foreach (var character in text.EnumerateRunes())
        {
            if (!replacementTable.TryGetValue(character, out var replacement))
            {
                output.Append(character);
            }
            else if (replacement is not null)
            {
                output.Append(replacement.Value);
            }
        }

        return output.ToString();
    }
}
