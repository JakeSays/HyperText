using System;

namespace HyperText.Dom;

// HTML only ignores the case of the letters from A to Z. .NET's invariant methods would also change
// letters such as "É".
internal static class AsciiLetters
{
    // The difference between "a" and "A".
    private const int CaseBit = 0x20;

    public static string ToLower(string text)
    {
        return text.AsSpan().ContainsAnyInRange('A', 'Z')
            ? string.Create(text.Length, text, Lower)
            : text;
    }

    public static string ToUpper(string text)
    {
        return text.AsSpan().ContainsAnyInRange('a', 'z')
            ? string.Create(text.Length, text, Raise)
            : text;
    }

    // Ascii.EqualsIgnoreCase returns false as soon as it finds any other letter, even if it is the
    // same in both.
    public static bool AreEqualIgnoringCase(string first, string second)
    {
        if (first.Length != second.Length)
        {
            return false;
        }

        for (var i = 0; i < first.Length; i++)
        {
            if (first[i] != second[i] && !(char.IsAsciiLetter(first[i]) && (first[i] ^ second[i]) == CaseBit))
            {
                return false;
            }
        }

        return true;
    }

    private static void Lower(Span<char> target, string source)
    {
        for (var i = 0; i < source.Length; i++)
        {
            target[i] = char.IsAsciiLetterUpper(source[i])
                ? char.ToLowerInvariant(source[i])
                : source[i];
        }
    }

    private static void Raise(Span<char> target, string source)
    {
        for (var i = 0; i < source.Length; i++)
        {
            target[i] = char.IsAsciiLetterLower(source[i])
                ? char.ToUpperInvariant(source[i])
                : source[i];
        }
    }
}
