using System;
using System.Buffers;
using System.Globalization;
using System.Text;

namespace HyperText.Layout.Text;

// Finds the characters as a user counts them. .NET lacks the rule GB9c of
// https://unicode.org/reports/tr29/, which keeps the consonants of an Indic script together if a
// sign connects them.
internal static class TextElements
{
    private const int FirstConsonant = 0x915;

    private static readonly Lazy<CharacterRanges> Consonants = new(() => CharacterRanges.Load(typeof(TextElements).Assembly, "IndicConsonants.txt"));
    private static readonly Lazy<CharacterRanges> Linkers = new(() => CharacterRanges.Load(typeof(TextElements).Assembly, "IndicLinkers.txt"));

    // The length of the first character, or zero if the text is empty
    public static int FindLength(ReadOnlySpan<char> text)
    {
        var length = StringInfo.GetNextTextElementLength(text);
        while (length < text.Length
            && text[length] >= FirstConsonant
            && StartsWithConsonant(text[length..])
            && EndsWithLinker(text[..length]))
        {
            length += StringInfo.GetNextTextElementLength(text[length..]);
        }

        return length;
    }

    public static int Count(ReadOnlySpan<char> text)
    {
        var count = 0;
        while (!text.IsEmpty)
        {
            text = text[FindLength(text)..];
            count++;
        }

        return count;
    }

    private static bool StartsWithConsonant(ReadOnlySpan<char> text)
    {
        return Rune.DecodeFromUtf16(text, out var character, out _) is OperationStatus.Done && Consonants.Value.Contains(character.Value);
    }

    // Whether a consonant is before the end, with at least one connecting sign and nothing else but
    // marks after it
    private static bool EndsWithLinker(ReadOnlySpan<char> text)
    {
        var hasLinker = false;
        while (Rune.DecodeLastFromUtf16(text, out var character, out var length) is OperationStatus.Done)
        {
            if (Linkers.Value.Contains(character.Value))
            {
                hasLinker = true;
            }
            else if (!IsExtension(character))
            {
                return hasLinker && Consonants.Value.Contains(character.Value);
            }

            text = text[..^length];
        }

        return false;
    }

    private static bool IsExtension(Rune character)
    {
        const int Joiner = 0x200D;
        return character.Value == Joiner || Rune.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark;
    }
}
