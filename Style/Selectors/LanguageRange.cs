using System;

namespace Std.Html.Style.Selectors;

// Compares languages as RFC 4647 defines it for extended filtering: "de-DE" also matches "de-Latn-DE".
internal static class LanguageRange
{
    private const char Separator = '-';
    private const string Any = "*";

    public static bool Matches(string range, string language)
    {
        if (range.Length == 0 || language.Length == 0)
        {
            return range.Length == language.Length;
        }

        var rangeParts = range.Split(Separator);
        var languageParts = language.Split(Separator);
        if (rangeParts[0] is not Any && !AreEqual(rangeParts[0], languageParts[0]))
        {
            return false;
        }

        var languageIndex = 1;
        foreach (var part in rangeParts.AsSpan(1))
        {
            if (part is Any)
            {
                continue;
            }

            // The language can have more parts between those of the range. A single letter starts an extension, which the range
            // would have to contain.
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

    private static bool AreEqual(string first, string second)
    {
        return first.Equals(second, StringComparison.OrdinalIgnoreCase);
    }
}
