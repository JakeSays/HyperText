using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Std.Html.Layout.Text;

// Changes the case of a text, with the rules of the Unicode standard for single languages and for characters whose upper case
// has several letters. The methods of the framework only replace each character by one other.
internal static class CaseMapping
{
    private const char CommentMark = '#';
    private const char FinalSigma = '\u03C2';
    private const char Sigma = '\u03C3';
    private const char CapitalSigma = '\u03A3';
    private const char CapitalDottedI = '\u0130';
    private const char DotAbove = '\u0307';
    private const char CombiningDiaeresis = '\u0308';
    private const char EtaWithAccent = '\u03AE';
    private const char CapitalEtaWithAccent = '\u0389';

    private static readonly Lazy<Dictionary<char, SpecialCase>> SpecialCases = new(LoadSpecialCases);

    public static string ToUpper(string text, string language)
    {
        if (IsLanguage(language, "el"))
        {
            text = RemoveGreekAccents(text);
        }

        var culture = FindCulture(language);
        var result = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.IsBmp && SpecialCases.Value.TryGetValue((char)rune.Value, out var specialCase))
            {
                result.Append(specialCase.Upper);
            }
            else
            {
                result.Append(Rune.ToUpper(rune, culture).ToString());
            }
        }

        return result.ToString();
    }

    public static string ToLower(string text, string language)
    {
        var culture = FindCulture(language);
        var isTurkic = IsLanguage(language, "tr") || IsLanguage(language, "az");
        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == CapitalSigma)
            {
                result.Append(IsAtWordEnd(text, i) ? FinalSigma : Sigma);
                continue;
            }

            if (text[i] == CapitalDottedI && !isTurkic)
            {
                result.Append('i').Append(DotAbove);
                continue;
            }

            Rune.DecodeFromUtf16(text.AsSpan(i), out var rune, out var length);
            result.Append(Rune.ToLower(rune, culture).ToString());
            i += length - 1;
        }

        return result.ToString();
    }

    // Changes the first letter of each word. The character before the text tells whether the text starts within a word.
    public static string Capitalize(string text, char previous, string language)
    {
        const char NoBreakSpace = '\u00A0';
        var context = (previous + text).Replace(NoBreakSpace, ' ');
        var culture = FindCulture(language);
        var isDutch = IsLanguage(language, "nl");
        var result = new StringBuilder(text.Length);
        var start = 0;
        while (start < context.Length)
        {
            var end = WordRules.FindEnd(context, start);
            var wordStart = Math.Max(start - 1, 0);
            var word = text.AsSpan(wordStart, end - 1 - wordStart);
            if (start == 0)
            {
                result.Append(word);
            }
            else
            {
                AppendTitle(result, word, culture, isDutch);
            }

            start = end;
        }

        return result.ToString();
    }

    private static void AppendTitle(StringBuilder result, ReadOnlySpan<char> word, CultureInfo culture, bool isDutch)
    {
        // Quotes and the like before the first letter do not count.
        var index = 0;
        while (index < word.Length && !StartsTitle(word[index]))
        {
            index++;
        }

        result.Append(word[..index]);
        word = word[index..];
        if (word.IsEmpty)
        {
            return;
        }

        if (isDutch && word.StartsWith("ij", StringComparison.OrdinalIgnoreCase))
        {
            result.Append("IJ").Append(word[2..]);
            return;
        }

        if (SpecialCases.Value.TryGetValue(word[0], out var specialCase))
        {
            result.Append(specialCase.Title).Append(word[1..]);
            return;
        }

        Rune.DecodeFromUtf16(word, out var rune, out var length);
        result.Append(FindTitleCase(rune, culture)).Append(word[length..]);
    }

    private static bool StartsTitle(char character)
    {
        return char.IsLetterOrDigit(character) || char.IsNumber(character) || char.IsSymbol(character) || char.IsSurrogate(character);
    }

    // Some characters stand for two letters, of which only the first one becomes larger.
    private static string FindTitleCase(Rune rune, CultureInfo culture)
    {
        return rune.Value switch
        {
            0x01C4 or 0x01C5 or 0x01C6 => "\u01C5",
            0x01C7 or 0x01C8 or 0x01C9 => "\u01C8",
            0x01CA or 0x01CB or 0x01CC => "\u01CB",
            0x01F1 or 0x01F2 or 0x01F3 => "\u01F2",
            >= 0x10D0 and <= 0x10FF => rune.ToString(),
            _ => Rune.ToUpper(rune, culture).ToString(),
        };
    }

    // The sigma has another form at the end of a word.
    private static bool IsAtWordEnd(string text, int index)
    {
        var before = index - 1;
        while (before >= 0 && IsIgnorable(text[before]))
        {
            before--;
        }

        var after = index + 1;
        while (after < text.Length && IsIgnorable(text[after]))
        {
            after++;
        }

        return before >= 0
            && char.IsLetter(text[before])
            && (after == text.Length || !char.IsLetter(text[after]));
    }

    private static bool IsIgnorable(char character)
    {
        return character is '\'' or '\u2019' or '.' or ':' or '\u00B7' or '\u00AD'
            || CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark
                or UnicodeCategory.EnclosingMark
                or UnicodeCategory.Format
                or UnicodeCategory.ModifierLetter
                or UnicodeCategory.ModifierSymbol;
    }

    private static bool IsLanguage(string language, string primary)
    {
        return language.StartsWith(primary, StringComparison.OrdinalIgnoreCase)
            && (language.Length == primary.Length || language[primary.Length] is '-' or '_');
    }

    // Only a few languages have their own rules for single characters.
    private static CultureInfo FindCulture(string language)
    {
        if (IsLanguage(language, "tr"))
        {
            return CultureInfo.GetCultureInfo("tr");
        }

        if (IsLanguage(language, "az"))
        {
            return CultureInfo.GetCultureInfo("az");
        }

        return IsLanguage(language, "lt")
            ? CultureInfo.GetCultureInfo("lt")
            : CultureInfo.InvariantCulture;
    }

    // Greek capital letters do not have accents, except for the word "or".
    private static string RemoveGreekAccents(string text)
    {
        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            var isLetter = character is (>= '\u0370' and <= '\u03FF') or (>= '\u1F00' and <= '\u1FFF');
            if (!isLetter)
            {
                result.Append(character);
                continue;
            }

            var isAlone = (i == 0 || !char.IsLetter(text[i - 1])) && (i + 1 == text.Length || !char.IsLetter(text[i + 1]));
            if (character == EtaWithAccent && isAlone)
            {
                result.Append(CapitalEtaWithAccent);
                continue;
            }

            var hadAccent = false;
            var hasDiaeresis = false;
            foreach (var part in character.ToString().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(part) is not UnicodeCategory.NonSpacingMark)
                {
                    result.Append(part);
                    continue;
                }

                hasDiaeresis |= part == CombiningDiaeresis;
                hadAccent |= part != CombiningDiaeresis;
            }

            // Without the accent, two vowels would look like one sound, so the second one gets a mark.
            var isBeforeVowel = i + 1 < text.Length && text[i + 1] is '\u03B9' or '\u03C5';
            var isVowel = result[^1] is '\u03B1' or '\u03B5' or '\u03B7' or '\u03BF' or '\u03C5' or '\u0391' or '\u0395' or '\u0397' or '\u039F' or '\u03A5';
            if (hasDiaeresis)
            {
                result.Append(CombiningDiaeresis);
            }
            else if (hadAccent && isBeforeVowel && isVowel)
            {
                i++;
                result.Append(text[i]).Append(CombiningDiaeresis);
            }
        }

        return result.ToString().Normalize(NormalizationForm.FormC);
    }

    private static Dictionary<char, SpecialCase> LoadSpecialCases()
    {
        using var stream = typeof(CaseMapping).Assembly.GetManifestResourceStream("SpecialCases.txt")
            ?? throw new InvalidOperationException("The table of special cases does not exist.");
        using var reader = new StreamReader(stream);
        var cases = new Dictionary<char, SpecialCase>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == CommentMark)
            {
                continue;
            }

            var parts = line.Split(';');
            cases.Add(ParseText(parts[0])[0], new SpecialCase(ParseText(parts[1]), ParseText(parts[2])));
        }

        return cases;
    }

    private static string ParseText(string numbers)
    {
        var text = new StringBuilder();
        foreach (var number in numbers.Split(' '))
        {
            text.Append((char)int.Parse(number, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
        }

        return text.ToString();
    }

    private readonly struct SpecialCase
    {
        public string Title { get; }

        public string Upper { get; }

        public SpecialCase(string title, string upper)
        {
            Title = title;
            Upper = upper;
        }
    }
}
