using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using HyperText.Css.Rules;
using HyperText.Layout.Boxes;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Rules;

namespace HyperText.Layout.Lists;

// The counter styles of a document, together with those that every document has.
internal sealed class CounterStyles
{
    private const string DecimalName = "decimal";

    private static readonly FrozenDictionary<string, CounterAlgorithm> Algorithms = new Dictionary<string, CounterAlgorithm>
    {
        ["hebrew"] = CounterAlgorithm.Hebrew,
        ["lower-armenian"] = CounterAlgorithm.LowerArmenian,
        ["armenian"] = CounterAlgorithm.UpperArmenian,
        ["ethiopic-numeric"] = CounterAlgorithm.EthiopicNumeric,
        ["simp-chinese-informal"] = CounterAlgorithm.SimplifiedChineseInformal,
        ["simp-chinese-formal"] = CounterAlgorithm.SimplifiedChineseFormal,
        ["trad-chinese-informal"] = CounterAlgorithm.TraditionalChineseInformal,
        ["trad-chinese-formal"] = CounterAlgorithm.TraditionalChineseFormal,
        ["korean-hangul-formal"] = CounterAlgorithm.KoreanHangulFormal,
        ["korean-hanja-informal"] = CounterAlgorithm.KoreanHanjaInformal,
        ["korean-hanja-formal"] = CounterAlgorithm.KoreanHanjaFormal,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, LayoutTextKind> Symbols = new Dictionary<string, LayoutTextKind>
    {
        ["disc"] = LayoutTextKind.Disc,
        ["circle"] = LayoutTextKind.Circle,
        ["square"] = LayoutTextKind.Square,
        ["disclosure-open"] = LayoutTextKind.OpenTriangle,
        ["disclosure-closed"] = LayoutTextKind.ClosedTriangle,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    // The predefined styles depend on each other, but never on those of a page.
    private static readonly Lazy<FrozenDictionary<string, CounterStyle>> PredefinedStyles = new(CreatePredefinedStyles);

    private readonly StyleDefinitions _definitions;
    private readonly MediaValueContext _context;

    // The styles of the document that were necessary until now
    private readonly Dictionary<string, CounterStyle> _styles = new(StringComparer.Ordinal);

    private static CounterStyle Decimal => PredefinedStyles.Value[DecimalName];

    public CounterStyles(StyleDefinitions definitions, StyleEnvironment environment)
    {
        _definitions = definitions;
        _context = new MediaValueContext(environment);
    }

    // Every unknown name stands for the usual numbers.
    public CounterStyle GetStyle(string name)
    {
        // Each rule can extend another one. If they do so in a circle, all of them extend the usual
        // numbers instead.
        var chain = new List<CssDescriptorRule>();
        var names = new Dictionary<string, int>(StringComparer.Ordinal);
        CounterStyle? style;
        while (!_styles.TryGetValue(name, out style))
        {
            if (_definitions.FindCounterStyle(name) is not { } rule)
            {
                style = PredefinedStyles.Value.GetValueOrDefault(name, Decimal);
                break;
            }

            if (names.TryGetValue(name, out var start))
            {
                for (var i = start; i < chain.Count; i++)
                {
                    _styles.Add(chain[i].Name, new CounterStyle(chain[i], Decimal, null, null, _context));
                }

                chain.RemoveRange(start, chain.Count - start);
                style = _styles[name];
                break;
            }

            names.Add(name, chain.Count);
            chain.Add(rule);
            if (CounterStyle.FindExtendedName(rule) is not { } extendedName)
            {
                style = null;
                break;
            }

            name = extendedName;
        }

        for (var i = chain.Count; i >= 1; i--)
        {
            style = new CounterStyle(chain[i - 1], style, null, null, _context);
            _styles.Add(chain[i - 1].Name, style);
        }

        return style ?? Decimal;
    }

    // The text of a number, between the prefix and the suffix. Styles can hand over the numbers
    // that they do not cover.
    public string CreateText(CounterStyle style, int number)
    {
        var text = style.FindText(number);
        if (text is not null)
        {
            return text;
        }

        var visitedStyles = new HashSet<CounterStyle>();
        while (visitedStyles.Add(style))
        {
            style = GetStyle(style.FallbackName);
            text = style.FindText(number);
            if (text is not null)
            {
                return text;
            }
        }

        return Decimal.FindText(number) ?? "";
    }

    private static FrozenDictionary<string, CounterStyle> CreatePredefinedStyles()
    {
        var styles = new Dictionary<string, CounterStyle>(StringComparer.Ordinal);
        foreach (var rule in DefaultStyleSheets.CounterStyles.Rules)
        {
            // Each style is after the one that it extends.
            var definition = (CssDescriptorRule)rule;
            var extended = CounterStyle.FindExtendedName(definition) is { } name
                ? styles[name]
                : null;
            CounterAlgorithm? algorithm = Algorithms.TryGetValue(definition.Name, out var knownAlgorithm)
                ? knownAlgorithm
                : null;
            LayoutTextKind? symbol = Symbols.TryGetValue(definition.Name, out var knownSymbol)
                ? knownSymbol
                : null;
            styles.Add(definition.Name, new CounterStyle(definition, extended, algorithm, symbol, null));
        }

        return styles.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
