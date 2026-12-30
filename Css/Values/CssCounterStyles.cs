using System;
using System.Collections.Frozen;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// The names of the counter styles that every browser has, such as "upper-roman".
internal static class CssCounterStyles
{
    private static readonly FrozenSet<string> Names = FrozenSet.Create(
        StringComparer.Ordinal,
        "arabic-indic",
        "armenian",
        "bengali",
        "cambodian",
        "circle",
        "cjk-decimal",
        "cjk-earthly-branch",
        "cjk-heavenly-stem",
        "cjk-ideographic",
        "decimal",
        "decimal-leading-zero",
        "devanagari",
        "disc",
        "disclosure-closed",
        "disclosure-open",
        "ethiopic-halehame",
        "ethiopic-halehame-am",
        "ethiopic-halehame-ti-er",
        "ethiopic-halehame-ti-et",
        "ethiopic-numeric",
        "georgian",
        "gujarati",
        "gurmukhi",
        "hangul",
        "hangul-consonant",
        "hebrew",
        "hiragana",
        "hiragana-iroha",
        "japanese-formal",
        "japanese-informal",
        "kannada",
        "katakana",
        "katakana-iroha",
        "khmer",
        "korean-hangul-formal",
        "korean-hanja-formal",
        "korean-hanja-informal",
        "lao",
        "lower-alpha",
        "lower-armenian",
        "lower-greek",
        "lower-latin",
        "lower-roman",
        "malayalam",
        "mongolian",
        "myanmar",
        "oriya",
        "persian",
        "simp-chinese-formal",
        "simp-chinese-informal",
        "square",
        "tamil",
        "telugu",
        "thai",
        "tibetan",
        "trad-chinese-formal",
        "trad-chinese-informal",
        "upper-alpha",
        "upper-armenian",
        "upper-latin",
        "upper-roman",
        "urdu");

    // The case matters for the names of a page, but not for these.
    public static string NormalizeName(string name)
    {
        var lowercaseName = CssCharacters.ToLowercase(name);
        return Names.Contains(lowercaseName)
            ? lowercaseName
            : name;
    }
}
