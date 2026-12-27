using System;

namespace Std.Html.Layout.Text;

// The rules for line breaks in all languages. Each file is only loaded if a text needs it. The rules are not thread-safe, so
// each thread has its own object.
internal sealed class LineBreakRuleSets
{
    private const int NormalIndex = 0;
    private const int StrictIndex = 1;
    private const int LooseIndex = 2;
    private const int NormalEastAsianIndex = 3;
    private const int LooseEastAsianIndex = 4;

    private static readonly string[] FileNames =
    [
        "line_normal.brk",
        "line.brk",
        "line_loose.brk",
        "line_normal_cj.brk",
        "line_loose_cj.brk",
    ];

    private readonly BreakRules?[] _rules = new BreakRules?[FileNames.Length];

    public BreakRules Find(string language, LineBreakStrictness strictness)
    {
        var index = FindIndex(language, strictness);
        return _rules[index] ??= BreakRules.Load(FileNames[index]);
    }

    private static int FindIndex(string language, LineBreakStrictness strictness)
    {
        var separator = language.IndexOfAny(['-', '_']);
        var primary = separator < 0
            ? language
            : language[..separator];
        var isChinese = primary.Equals("zh", StringComparison.OrdinalIgnoreCase);
        var isEastAsian = isChinese
            || primary.Equals("ja", StringComparison.OrdinalIgnoreCase)
            || primary.Equals("ko", StringComparison.OrdinalIgnoreCase);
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
