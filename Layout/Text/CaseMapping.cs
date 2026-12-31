using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace HyperText.Layout.Text;

// Changes the case of a text, with the rules of the Unicode standard for single languages and for
// characters whose upper case has several letters. The methods of the framework only replace each
// character by one other.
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
    private const char DotlessI = '\u0131';
    private const char LongS = '\u017F';
    private const char KelvinSign = '\u212A';

    // The letters whose dot disappears below an accent, from the Unicode property "Soft_Dotted"
    private const string SoftDottedLetters =
        "ij\u012F\u0249\u0268\u029D\u02B2\u03F3\u0456\u0458\u1D62\u1D96\u1DA4\u1DA8\u1E2D\u1ECB\u2071\u2148\u2149\u2C7C";

    private static readonly Lazy<Dictionary<char, SpecialCase>> SpecialCases = new(LoadSpecialCases);

    public static string ToUpper(string text, string language)
    {
        if (IsLanguage(language, "el"))
        {
            text = RemoveGreekAccents(text);
        }

        var isTurkic = IsTurkic(language);
        var isLithuanian = IsLanguage(language, "lt");
        var result = new StringBuilder(text.Length);
        var index = 0;
        while (index < text.Length)
        {
            Rune.DecodeFromUtf16(text.AsSpan(index), out var rune, out var length);
            if (rune.IsBmp && SpecialCases.Value.TryGetValue((char)rune.Value, out var specialCase))
            {
                result.Append(specialCase.Upper);
            }
            else if (!isLithuanian || rune.Value != DotAbove || !IsAfterLetter(text, index, SoftDottedLetters))
            {
                result.Append(ToUpper(rune, isTurkic).ToString());
            }

            index += length;
        }

        return result.ToString();
    }

    // Whether the capital letter is another character, in any language.
    public static bool ChangesInUpperCase(Rune character)
    {
        return (character.IsBmp && SpecialCases.Value.ContainsKey((char)character.Value))
            || ToUpper(character, false) != character;
    }

    public static string ToLower(string text, string language)
    {
        var isTurkic = IsTurkic(language);
        var isLithuanian = IsLanguage(language, "lt");
        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == CapitalSigma)
            {
                var sigma = IsAtWordEnd(text, i)
                    ? FinalSigma
                    : Sigma;
                result.Append(sigma);
                continue;
            }

            if (text[i] == CapitalDottedI && !isTurkic)
            {
                result.Append('i').Append(DotAbove);
                continue;
            }

            if (isTurkic && text[i] == 'I' && IsBeforeDot(text, i))
            {
                result.Append('i');
                continue;
            }

            if (isTurkic && text[i] == DotAbove && IsAfterLetter(text, i, "I"))
            {
                // The letter before contains the dot already.
                continue;
            }

            if (isLithuanian && FindLithuanianForm(text, i) is { } form)
            {
                result.Append(form);
                continue;
            }

            if (text[i] == KelvinSign)
            {
                result.Append('k');
                continue;
            }

            Rune.DecodeFromUtf16(text.AsSpan(i), out var rune, out var length);
            result.Append(ToLower(rune, isTurkic).ToString());
            i += length - 1;
        }

        return result.ToString();
    }

    private static Rune ToLower(Rune character, bool isTurkic)
    {
        return character.Value switch
        {
            'I' when isTurkic => new Rune(DotlessI),
            CapitalDottedI when isTurkic => new Rune('i'),
            _ => Rune.ToLowerInvariant(character),
        };
    }

    // Changes the first letter of each word. The character before the text shows whether the text
    // starts within a word.
    public static string Capitalize(string text, Rune previous, string language)
    {
        const char NoBreakSpace = '\u00A0';
        var context = (previous + text).Replace(NoBreakSpace, ' ');
        var previousLength = previous.Utf16SequenceLength;
        var isTurkic = IsTurkic(language);
        var isDutch = IsLanguage(language, "nl");
        var result = new StringBuilder(text.Length);
        var start = 0;
        while (start < context.Length)
        {
            // Languages that lack spaces between their words do not have capital letters either.
            var end = WordRules.FindRuleEnd(context, start);
            var wordStart = Math.Max(start - previousLength, 0);
            var word = text.AsSpan(wordStart, end - previousLength - wordStart);
            if (start == 0)
            {
                result.Append(word);
            }
            else
            {
                AppendTitle(result, word, isTurkic, isDutch);
            }

            start = end;
        }

        return result.ToString();
    }

    // The framework leaves characters unchanged whose capital letter is a usual Latin one, for
    // example the Turkish "i" that lacks its dot.
    private static Rune ToUpper(Rune character, bool isTurkic)
    {
        return character.Value switch
        {
            'i' when isTurkic => new Rune(CapitalDottedI),
            DotlessI => new Rune('I'),
            LongS => new Rune('S'),
            _ => Rune.ToUpperInvariant(character),
        };
    }

    private static void AppendTitle(StringBuilder result, ReadOnlySpan<char> word, bool isTurkic, bool isDutch)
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
        result.Append(FindTitleCase(rune, isTurkic)).Append(word[length..]);
    }

    private static bool StartsTitle(char character)
    {
        return char.IsLetterOrDigit(character) || char.IsNumber(character) || char.IsSymbol(character) || char.IsSurrogate(character);
    }

    // Some characters stand for two letters, of which only the first one becomes larger.
    private static string FindTitleCase(Rune rune, bool isTurkic)
    {
        return rune.Value switch
        {
            0x01C4 or 0x01C5 or 0x01C6 => "\u01C5",
            0x01C7 or 0x01C8 or 0x01C9 => "\u01C8",
            0x01CA or 0x01CB or 0x01CC => "\u01CB",
            0x01F1 or 0x01F2 or 0x01F3 => "\u01F2",
            >= 0x10D0 and <= 0x10FF => rune.ToString(),
            _ => ToUpper(rune, isTurkic).ToString(),
        };
    }

    // Small Lithuanian letters keep their dot below an accent. The result is null if the usual rule
    // applies.
    private static string? FindLithuanianForm(string text, int index)
    {
        return text[index] switch
        {
            'I' when IsBelowAccent(text, index) => "i\u0307",
            'J' when IsBelowAccent(text, index) => "j\u0307",
            '\u012E' when IsBelowAccent(text, index) => "\u012F\u0307",
            '\u00CC' => "i\u0307\u0300",
            '\u00CD' => "i\u0307\u0301",
            '\u0128' => "i\u0307\u0303",
            _ => null,
        };
    }

    // Whether one of the marks after a letter is above it.
    private static bool IsBelowAccent(string text, int index)
    {
        for (var i = index + 1; i < text.Length && IsMark(text[i]); i++)
        {
            if (IsMarkAbove(text[i]))
            {
                return true;
            }
        }

        return false;
    }

    // Whether the first mark above the letter is a dot.
    private static bool IsBeforeDot(string text, int index)
    {
        for (var i = index + 1; i < text.Length && IsMark(text[i]); i++)
        {
            if (IsMarkAbove(text[i]))
            {
                return text[i] == DotAbove;
            }
        }

        return false;
    }

    // Whether a mark is the first one above one of the letters.
    private static bool IsAfterLetter(string text, int index, string letters)
    {
        for (var i = index; i >= 1; i--)
        {
            var previous = text[i - 1];
            if (IsMarkAbove(previous) || !IsMark(previous))
            {
                return letters.Contains(previous);
            }
        }

        return false;
    }

    private static bool IsMark(char character)
    {
        return CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark;
    }

    // The marks with the combining class 230 in the usual blocks. The framework does not know this
    // class.
    private static bool IsMarkAbove(char character)
    {
        return character is
            (>= '\u0300' and <= '\u0314') or
            (>= '\u033D' and <= '\u0344') or
            '\u0346' or
            (>= '\u034A' and <= '\u034C') or
            (>= '\u0350' and <= '\u0352') or
            '\u0357' or
            '\u035B' or
            (>= '\u0363' and <= '\u036F') or
            (>= '\u0483' and <= '\u0487');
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

    // Whether the letter "i" keeps its dot in both cases. An application can lack the cultures of
    // the framework, so they do not decide about this.
    private static bool IsTurkic(string language)
    {
        return IsLanguage(language, "tr") || IsLanguage(language, "az");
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

            // After the loss of the accent, two vowels would look like one sound, so the second one
            // gets a mark.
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
