using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Lists;

// The marks around quotes, for "open-quote" and "close-quote". Each language has its own.
internal static class QuotationMarks
{
    private const string ResourceName = "QuotationMarks.txt";
    private const char CommentMark = '#';
    private const int MarksPerLevel = 2;

    private static readonly ImmutableArray<string> UsualMarks = ["“", "”", "‘", "’"];

    private static readonly Lazy<FrozenDictionary<string, ImmutableArray<string>>> Languages = new(LoadLanguages);

    // The depth is the number of quotes around this one. Deeper quotes than the style describes use
    // the last marks.
    public static string GetMark(ComputedStyle style, int depth, bool isOpening)
    {
        var marks = GetMarks(style);
        if (marks.IsEmpty)
        {
            return "";
        }

        var level = int.Min(depth, (marks.Length / MarksPerLevel) - 1);
        var index = level * MarksPerLevel;
        return isOpening
            ? marks[index]
            : marks[index + 1];
    }

    private static ImmutableArray<string> GetMarks(ComputedStyle style)
    {
        switch (style.List.Quotes)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.None }:
                return [];
            case CssListValue list:
                var marks = ImmutableArray.CreateBuilder<string>(list.Values.Length);
                foreach (var item in list.Values)
                {
                    marks.Add(((CssStringValue)item).Text);
                }

                return marks.MoveToImmutable();
            default:
                return FindMarks(style.Language);
        }
    }

    // The marks for "de-AT" are those for "de", if the resource does not have an entry of its own.
    private static ImmutableArray<string> FindMarks(string language)
    {
        while (language.Length > 0)
        {
            if (Languages.Value.TryGetValue(language, out var marks))
            {
                return marks;
            }

            var separator = language.LastIndexOf('-');
            language = separator < 0
                ? ""
                : language[..separator];
        }

        return UsualMarks;
    }

    private static FrozenDictionary<string, ImmutableArray<string>> LoadLanguages()
    {
        using var stream = typeof(QuotationMarks).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource '{ResourceName}' does not exist.");
        using var reader = new StreamReader(stream);
        var languages = new Dictionary<string, ImmutableArray<string>>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0 && line[0] != CommentMark)
            {
                var parts = line.Split(' ');
                languages.Add(parts[0], [.. parts[1..]]);
            }
        }

        return languages.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }
}
