using System;

namespace HyperText.Style.Selectors;

// Compares languages as RFC 4647 defines it for extended filtering: "de-DE" also matches
// "de-Latn-DE".
internal static class LanguageRange
{
    private const char Separator = '-';
    private const string Any = "*";

    public static bool Matches(string range, string language)
    {
        // Only an empty range matches an unknown language.
        if (range.Length == 0 || language.Length == 0)
        {
            return range.Length == language.Length;
        }

        var rangeParts = range.Split(Separator);
        var languageParts = language.Split(Separator);
        if (!AreValid(rangeParts, true) || !AreValid(languageParts, false))
        {
            return false;
        }

        if (rangeParts[0] is not Any && !AreEqual(rangeParts[0], languageParts[0]))
        {
            return false;
        }

        var languageIndex = 1;
        foreach (var part in rangeParts.AsSpan(1))
        {
            // A part that can be anything still has to exist.
            if (part is Any)
            {
                if (languageIndex == languageParts.Length)
                {
                    return false;
                }

                languageIndex++;
                continue;
            }

            // The language can have more parts between those of the range. A single letter starts
            // an extension, which the range would have to contain.
            while (languageIndex < languageParts.Length && !AreEqual(part, languageParts[languageIndex]))
            {
                if (languageParts[languageIndex].Length == 1)
                {
                    return false;
                }

                languageIndex++;
            }

            if (languageIndex == languageParts.Length)
            {
                return false;
            }

            languageIndex++;
        }

        return true;
    }

    // The first part consists of letters, and the others can also contain digits. Something else is
    // not a language.
    private static bool AreValid(string[] parts, bool allowsAny)
    {
        const int MaximumLength = 8;
        for (var i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (part is Any && allowsAny)
            {
                continue;
            }

            if (part.Length is 0 or > MaximumLength)
            {
                return false;
            }

            foreach (var character in part)
            {
                var isValid = i == 0
                    ? char.IsAsciiLetter(character)
                    : char.IsAsciiLetterOrDigit(character);
                if (!isValid)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool AreEqual(string first, string second)
    {
        return first.Equals(second, StringComparison.OrdinalIgnoreCase);
    }
}
