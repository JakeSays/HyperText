using System;

namespace HyperText.Parsing;

// Finds encodings by the labels that messages use for them.
internal static class EncodingRegistry
{
    // Longer than any label. A hostile one can have any length and must not use memory for it.
    private const int MaximumLabelLength = 64;
    private const string WhiteSpace = " \t\n\f\r";

    // The result is null for a label that browsers do not know either.
    public static CharacterEncoding? FindEncoding(ReadOnlySpan<char> label)
    {
        var trimmed = label.Trim(WhiteSpace);
        if (trimmed.Length > MaximumLabelLength)
        {
            return null;
        }

        Span<char> lowercase = stackalloc char[MaximumLabelLength];
        for (var i = 0; i < trimmed.Length; i++)
        {
            lowercase[i] = char.IsAsciiLetterUpper(trimmed[i])
                ? char.ToLowerInvariant(trimmed[i])
                : trimmed[i];
        }

        return EncodingLabels.Find(lowercase[..trimmed.Length]);
    }

    // For a label in the markup itself. The markup was readable as single bytes, so a declaration
    // of UTF-16 is wrong, and UTF-8 is the likely meaning.
    public static CharacterEncoding? FindMarkupEncoding(ReadOnlySpan<char> label)
    {
        var encoding = FindEncoding(label);
        return encoding is CharacterEncoding.Utf16BigEndian or CharacterEncoding.Utf16LittleEndian
            ? CharacterEncoding.Utf8
            : encoding;
    }
}
