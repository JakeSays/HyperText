using System;

namespace HyperText.Layout.Text;

// The rules for line breaks in all languages. Each file is only loaded if a text needs it. The
// rules are not thread-safe, so each thread has its own object.
internal sealed class LineBreakRuleSets
{
    private const int NormalIndex = 0;
    private const int StrictIndex = 1;
    private const int LooseIndex = 2;
    private const int NormalEastAsianIndex = 3;
    private const int LooseEastAsianIndex = 4;
    private const int PhraseIndex = 5;
    private const int NormalPhraseIndex = 6;
    private const int LoosePhraseIndex = 7;

    private static readonly string[] FileNames =
    [
        "line_normal.brk",
        "line.brk",
        "line_loose.brk",
        "line_normal_cj.brk",
        "line_loose_cj.brk",
        "line_phrase_cj.brk",
        "line_normal_phrase_cj.brk",
        "line_loose_phrase_cj.brk",
    ];

    private readonly BreakRules?[] _rules = new BreakRules?[FileNames.Length];

    // Whether lines can end between phrases in this language. In all others, "word-break:
    // auto-phrase" only has the usual rules.
    public static bool HasPhrases(string language)
    {
        return IsLanguage(language, "ja") || IsLanguage(language, "ko");
    }

    public BreakRules Find(string language, LineBreakStrictness strictness, bool keepsPhrases)
    {
        var index = keepsPhrases && HasPhrases(language)
            ? FindPhraseIndex(strictness)
            : FindIndex(language, strictness);
        return _rules[index] ??= BreakRules.Load(FileNames[index]);
    }

    private static bool IsLanguage(string language, string name)
    {
        return language.StartsWith(name, StringComparison.OrdinalIgnoreCase)
            && (language.Length == name.Length || language[name.Length] is '-' or '_');
    }

    private static int FindPhraseIndex(LineBreakStrictness strictness)
    {
        return strictness switch
        {
            LineBreakStrictness.Default => PhraseIndex,
            LineBreakStrictness.Normal => NormalPhraseIndex,
            LineBreakStrictness.Loose => LoosePhraseIndex,
            LineBreakStrictness.Strict => PhraseIndex,
            _ => throw new ArgumentOutOfRangeException(nameof(strictness), strictness, "The strictness is not defined."),
        };
    }

    private static int FindIndex(string language, LineBreakStrictness strictness)
    {
        var isChinese = IsLanguage(language, "zh");
        var isEastAsian = isChinese || HasPhrases(language);
        return strictness switch
        {
            LineBreakStrictness.Default => isChinese
                ? NormalEastAsianIndex
                : NormalIndex,
            LineBreakStrictness.Normal => isEastAsian
                ? NormalEastAsianIndex
                : NormalIndex,
            LineBreakStrictness.Loose => isEastAsian
                ? LooseEastAsianIndex
                : LooseIndex,
            LineBreakStrictness.Strict => StrictIndex,
            _ => throw new ArgumentOutOfRangeException(nameof(strictness), strictness, "The strictness is not defined."),
        };
    }
}
