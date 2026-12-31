using System;
using System.Buffers;
using System.Text;

namespace HyperText.Layout.Text;

// Differences between Japanese syllables that the comparison of texts treats like accents, although
// they make other words.
internal static class KanaSounds
{
    // The marks after a letter that change its sound, for example from "ka" to "ga"
    private const char VoicedMark = '\u3099';
    private const char SemiVoicedMark = '\u309A';

    // Stand for a letter in the description of a text.
    private const char SmallLetter = 's';
    private const char NormalLetter = 'n';

    // Hiragana, katakana, and their narrow forms, all with their marks
    private static readonly SearchValues<char> JapaneseCharacters = SearchValues.Create(CreateRanges(
        '\u3041', '\u309F',
        '\u30A1', '\u30FF',
        '\u31F0', '\u31FF',
        '\uFF66', '\uFF9F'));

    // After the normalization, narrow forms do not exist anymore.
    private static readonly SearchValues<char> Letters = SearchValues.Create(CreateRanges(
        '\u3041', '\u3096',
        '\u30A1', '\u30FA',
        '\u31F0', '\u31FF'));

    private static readonly SearchValues<char> SmallLetters = SearchValues.Create(
        "\u3041\u3043\u3045\u3047\u3049\u3063\u3083\u3085\u3087\u308E\u3095\u3096"
        + "\u30A1\u30A3\u30A5\u30A7\u30A9\u30C3\u30E3\u30E5\u30E7\u30EE\u30F5\u30F6"
        + CreateRanges('\u31F0', '\u31FF'));

    // Whether two texts that are equal apart from accents also have the same Japanese sounds.
    public static bool AreEqual(ReadOnlySpan<char> first, ReadOnlySpan<char> second)
    {
        return Describe(first) == Describe(second);
    }

    // Whether the character belongs to the letter before it.
    public static bool IsMark(char character)
    {
        const char NarrowVoicedMark = '\uFF9E';
        const char NarrowSemiVoicedMark = '\uFF9F';
        return character is VoicedMark or SemiVoicedMark or NarrowVoicedMark or NarrowSemiVoicedMark;
    }

    private static string Describe(ReadOnlySpan<char> text)
    {
        if (text.IndexOfAny(JapaneseCharacters) < 0)
        {
            return "";
        }

        // The normalization fails for texts with incomplete characters, so it only gets the
        // Japanese ones.
        var characters = new StringBuilder();
        foreach (var character in text)
        {
            if (JapaneseCharacters.Contains(character))
            {
                characters.Append(character);
            }
        }

        var result = new StringBuilder();
        foreach (var character in characters.ToString().Normalize(NormalizationForm.FormKD))
        {
            if (IsMark(character))
            {
                result.Append(character);
            }
            else if (Letters.Contains(character))
            {
                var kind = SmallLetters.Contains(character)
                    ? SmallLetter
                    : NormalLetter;
                result.Append(kind);
            }
        }

        return result.ToString();
    }

    // All characters from the first to the second one of each pair
    private static string CreateRanges(params ReadOnlySpan<char> limits)
    {
        var result = new StringBuilder();
        for (var i = 0; i < limits.Length; i += 2)
        {
            for (var character = limits[i]; character <= limits[i + 1]; character++)
            {
                result.Append(character);
            }
        }

        return result.ToString();
    }
}
