using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css;
using HyperText.Css.Rules;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Text;

namespace HyperText.Layout.Lists;

// Turns the number of a list item or of another counter into its text.
internal sealed class CounterStyle
{
    // The standard demands at least 60 characters. Longer texts use the fallback, so that a page
    // cannot demand endless ones.
    private const int MaximumLength = 120;

    private const string UsualFallback = "decimal";

    private readonly CounterAlgorithm _algorithm;

    // The number of the first symbol, for the algorithm "Fixed"
    private readonly int _firstNumber = 1;
    private readonly ImmutableArray<string> _symbols = [];
    private readonly ImmutableArray<int> _weights = [];

    // If this is empty, the algorithm decides about the numbers that have a text.
    private readonly ImmutableArray<CounterRange> _ranges = [];
    private readonly string _negativePrefix = "-";
    private readonly string _negativeSuffix = "";
    private readonly int _minimumLength;
    private readonly string _filler = "";

    // The text before and after the number in a list
    public string Prefix { get; } = "";

    public string Suffix { get; } = ". ";

    // The name of the style for all numbers that this one does not cover
    public string FallbackName { get; } = UsualFallback;

    // The usual bullets do not need a font.
    public LayoutTextKind? Symbol { get; }

    // The function "symbols()"
    public CounterStyle(CssFunctionValue function)
    {
        var symbols = ImmutableArray.CreateBuilder<string>(function.Arguments.Length);
        _algorithm = CounterAlgorithm.Symbolic;
        foreach (var argument in function.Arguments)
        {
            if (argument is CssKeywordValue { Keyword: var keyword })
            {
                _algorithm = GetAlgorithm(keyword);
            }
            else
            {
                symbols.Add(GetText(argument));
            }
        }

        _symbols = symbols.DrainToImmutable();
        Suffix = " ";
    }

    // A rule of a style sheet. Everything that the rule does not have comes from the style that it
    // extends. The context is for calculations with lengths, which are not in the predefined
    // styles.
    public CounterStyle(
        CssDescriptorRule rule,
        CounterStyle? extended,
        CounterAlgorithm? predefinedAlgorithm,
        LayoutTextKind? symbol,
        CssValueContext? context)
    {
        Symbol = symbol;
        if (extended is not null)
        {
            // As in Chromium, only the triangles stay a drawing if another style extends them.
            Symbol = extended.Symbol is LayoutTextKind.OpenTriangle or LayoutTextKind.ClosedTriangle
                ? extended.Symbol
                : symbol;
            _algorithm = extended._algorithm;
            _firstNumber = extended._firstNumber;
            _symbols = extended._symbols;
            _weights = extended._weights;
            _ranges = extended._ranges;
            _negativePrefix = extended._negativePrefix;
            _negativeSuffix = extended._negativeSuffix;
            _minimumLength = extended._minimumLength;
            _filler = extended._filler;
            Prefix = extended.Prefix;
            Suffix = extended.Suffix;
            FallbackName = extended.FallbackName;
        }
        else
        {
            _algorithm = predefinedAlgorithm ?? FindAlgorithm(rule.Find(CssDescriptor.System), context, ref _firstNumber);
            ReadSymbols(rule, context, out _symbols, out _weights);
        }

        switch (rule.Find(CssDescriptor.Negative))
        {
            case CssPairValue pair:
                _negativePrefix = GetText(pair.First);
                _negativeSuffix = GetText(pair.Second);
                break;
            case { } value:
                _negativePrefix = GetText(value);
                _negativeSuffix = "";
                break;
        }

        if (rule.Find(CssDescriptor.Pad) is CssPairValue pad)
        {
            _minimumLength = ToInteger(pad.First, 0, context);
            _filler = GetText(pad.Second);
        }

        if (rule.Find(CssDescriptor.Range) is { } ranges)
        {
            _ranges = ReadRanges(ranges, context);
        }

        if (rule.Find(CssDescriptor.Prefix) is { } prefix)
        {
            Prefix = GetText(prefix);
        }

        if (rule.Find(CssDescriptor.Suffix) is { } suffix)
        {
            Suffix = GetText(suffix);
        }

        if (rule.Find(CssDescriptor.Fallback) is CssIdentifierValue fallback)
        {
            FallbackName = fallback.Name;
        }
    }

    // The name of the style that a rule extends, or null if the rule stands on its own.
    public static string? FindExtendedName(CssDescriptorRule rule)
    {
        return rule.Find(CssDescriptor.System) is CssPairValue { Second: CssIdentifierValue name }
            ? name.Name
            : null;
    }

    // The text between the prefix and the suffix, or null if the style does not cover the number.
    public string? FindText(int number)
    {
        if (_minimumLength > MaximumLength || !IsInRange(number) || FindPlainText(number) is not { } plainText)
        {
            return null;
        }

        var isNegative = number < 0 && _algorithm is not CounterAlgorithm.Cyclic and not CounterAlgorithm.Fixed;
        var length = CountCharacters(plainText);
        var text = new StringBuilder();
        if (isNegative)
        {
            length += CountCharacters(_negativePrefix) + CountCharacters(_negativeSuffix);
            text.Append(_negativePrefix);
        }

        for (var i = length; i < _minimumLength; i++)
        {
            text.Append(_filler);
        }

        text.Append(plainText);
        if (isNegative)
        {
            text.Append(_negativeSuffix);
        }

        return text.ToString();
    }

    private static int CountCharacters(string text)
    {
        return TextElements.Count(text);
    }

    private static CounterAlgorithm FindAlgorithm(CssValue? system, CssValueContext? context, ref int firstNumber)
    {
        switch (system)
        {
            case null:
                return CounterAlgorithm.Symbolic;
            case CssPairValue { First: CssKeywordValue fixedSystem } pair:
                firstNumber = ToInteger(pair.Second, 1, context);
                return GetAlgorithm(fixedSystem.Keyword);
            case CssKeywordValue keyword:
                return GetAlgorithm(keyword.Keyword);
            default:
                throw new ArgumentOutOfRangeException(nameof(system), system, "The system is not defined.");
        }
    }

    private static CounterAlgorithm GetAlgorithm(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Cyclic => CounterAlgorithm.Cyclic,
            CssValueKeyword.Fixed => CounterAlgorithm.Fixed,
            CssValueKeyword.Numeric => CounterAlgorithm.Numeric,
            CssValueKeyword.Symbolic => CounterAlgorithm.Symbolic,
            CssValueKeyword.Alphabetic => CounterAlgorithm.Alphabetic,
            CssValueKeyword.Additive => CounterAlgorithm.Additive,
            _ => throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The system is not defined."),
        };
    }

    private static void ReadSymbols(
        CssDescriptorRule rule,
        CssValueContext? context,
        out ImmutableArray<string> symbols,
        out ImmutableArray<int> weights)
    {
        var symbolList = ImmutableArray.CreateBuilder<string>();
        var weightList = ImmutableArray.CreateBuilder<int>();
        if (rule.Find(CssDescriptor.System) is CssKeywordValue { Keyword: CssValueKeyword.Additive })
        {
            foreach (var item in ((CssListValue)rule.Find(CssDescriptor.AdditiveSymbols)!).Values)
            {
                var pair = (CssPairValue)item;
                weightList.Add(ToInteger(pair.First, 0, context));
                symbolList.Add(GetText(pair.Second));
            }
        }
        else if (rule.Find(CssDescriptor.Symbols) is CssListValue list)
        {
            foreach (var item in list.Values)
            {
                symbolList.Add(GetText(item));
            }
        }

        symbols = symbolList.DrainToImmutable();
        weights = weightList.DrainToImmutable();
    }

    private static ImmutableArray<CounterRange> ReadRanges(CssValue value, CssValueContext? context)
    {
        if (value is not CssListValue list)
        {
            return [];
        }

        var ranges = ImmutableArray.CreateBuilder<CounterRange>(list.Values.Length);
        foreach (var item in list.Values)
        {
            var pair = (CssPairValue)item;
            ranges.Add(new CounterRange(ToInteger(pair.First, int.MinValue, context), ToInteger(pair.Second, int.MaxValue, context)));
        }

        return ranges.MoveToImmutable();
    }

    // The default is for the word "infinite".
    private static int ToInteger(CssValue value, int defaultNumber, CssValueContext? context)
    {
        var computed = context is null
            ? value
            : value.Compute(context);
        var number = computed is CssNumericValue plain
            ? plain.Number
            : defaultNumber;
        return CounterChange.Round(number);
    }

    private static string GetText(CssValue symbol)
    {
        return symbol switch
        {
            CssStringValue text => text.Text,
            CssIdentifierValue name => name.Name,
            _ => throw new ArgumentOutOfRangeException(nameof(symbol), symbol, "A symbol is a text or a name."),
        };
    }

    private bool IsInRange(int number)
    {
        const int LargestHebrew = 999_999;
        const int LargestArmenian = 99_999_999;
        if (!_ranges.IsEmpty)
        {
            foreach (var range in _ranges)
            {
                if (range.Contains(number))
                {
                    return true;
                }
            }

            return false;
        }

        switch (_algorithm)
        {
            case CounterAlgorithm.Cyclic:
            case CounterAlgorithm.Fixed:
            case CounterAlgorithm.Numeric:
            case CounterAlgorithm.SimplifiedChineseInformal:
            case CounterAlgorithm.SimplifiedChineseFormal:
            case CounterAlgorithm.TraditionalChineseInformal:
            case CounterAlgorithm.TraditionalChineseFormal:
            case CounterAlgorithm.KoreanHangulFormal:
            case CounterAlgorithm.KoreanHanjaInformal:
            case CounterAlgorithm.KoreanHanjaFormal:
                return true;
            case CounterAlgorithm.Symbolic:
            case CounterAlgorithm.Alphabetic:
            case CounterAlgorithm.EthiopicNumeric:
                return number >= 1;
            case CounterAlgorithm.Additive:
                return number >= 0;
            case CounterAlgorithm.Hebrew:
                return number is >= 0 and <= LargestHebrew;
            case CounterAlgorithm.LowerArmenian:
            case CounterAlgorithm.UpperArmenian:
                return number is >= 1 and <= LargestArmenian;
            default:
                throw new InvalidOperationException($"The algorithm {_algorithm} is not defined.");
        }
    }

    private string? FindPlainText(int number)
    {
        // The smallest integer does not have a positive counterpart of the same type.
        var size = (uint)Math.Abs((long)number);
        switch (_algorithm)
        {
            case CounterAlgorithm.Cyclic:
                var remainder = (int)(((long)number - 1) % _symbols.Length);
                if (remainder < 0)
                {
                    remainder += _symbols.Length;
                }

                return _symbols[remainder];
            case CounterAlgorithm.Fixed:
                var index = (long)number - _firstNumber;
                return index >= 0 && index < _symbols.Length
                    ? _symbols[(int)index]
                    : null;
            case CounterAlgorithm.Numeric:
                return CreateNumeric(size);
            case CounterAlgorithm.Symbolic:
                return FindSymbolic(size);
            case CounterAlgorithm.Alphabetic:
                return CreateAlphabetic(size);
            case CounterAlgorithm.Additive:
                return FindAdditive(size);
            case CounterAlgorithm.Hebrew:
                return ScriptNumbers.CreateHebrew(size);
            case CounterAlgorithm.LowerArmenian:
                return ScriptNumbers.CreateArmenian(size, false);
            case CounterAlgorithm.UpperArmenian:
                return ScriptNumbers.CreateArmenian(size, true);
            case CounterAlgorithm.EthiopicNumeric:
                return ScriptNumbers.CreateEthiopic(size);
            case CounterAlgorithm.SimplifiedChineseInformal:
                return ScriptNumbers.CreateIdeographic(size, IdeographicDigits.SimplifiedChineseInformal);
            case CounterAlgorithm.SimplifiedChineseFormal:
                return ScriptNumbers.CreateIdeographic(size, IdeographicDigits.SimplifiedChineseFormal);
            case CounterAlgorithm.TraditionalChineseInformal:
                return ScriptNumbers.CreateIdeographic(size, IdeographicDigits.TraditionalChineseInformal);
            case CounterAlgorithm.TraditionalChineseFormal:
                return ScriptNumbers.CreateIdeographic(size, IdeographicDigits.TraditionalChineseFormal);
            case CounterAlgorithm.KoreanHangulFormal:
                return ScriptNumbers.CreateIdeographic(size, IdeographicDigits.KoreanHangulFormal);
            case CounterAlgorithm.KoreanHanjaInformal:
                return ScriptNumbers.CreateIdeographic(size, IdeographicDigits.KoreanHanjaInformal);
            case CounterAlgorithm.KoreanHanjaFormal:
                return ScriptNumbers.CreateIdeographic(size, IdeographicDigits.KoreanHanjaFormal);
            default:
                throw new InvalidOperationException($"The algorithm {_algorithm} is not defined.");
        }
    }

    private string CreateNumeric(uint number)
    {
        var count = (uint)_symbols.Length;
        var text = _symbols[(int)(number % count)];
        while (number >= count)
        {
            number /= count;
            text = _symbols[(int)(number % count)] + text;
        }

        return text;
    }

    private string CreateAlphabetic(uint number)
    {
        var count = (uint)_symbols.Length;
        var text = "";
        while (number > 0)
        {
            number--;
            text = _symbols[(int)(number % count)] + text;
            number /= count;
        }

        return text;
    }

    private string? FindSymbolic(uint number)
    {
        var count = (uint)_symbols.Length;
        var repetitions = (number + count - 1) / count;
        return number == 0 || repetitions > MaximumLength
            ? null
            : Repeat(_symbols[(int)((number - 1) % count)], (int)repetitions);
    }

    private string? FindAdditive(uint number)
    {
        if (number == 0)
        {
            return _weights[^1] == 0
                ? _symbols[^1]
                : null;
        }

        var text = "";
        var symbolCount = 0u;
        for (var i = 0; i < _weights.Length && number > 0 && _weights[i] > 0; i++)
        {
            var weight = (uint)_weights[i];
            var repetitions = number / weight;
            symbolCount += repetitions;
            if (repetitions > MaximumLength || symbolCount > MaximumLength)
            {
                return null;
            }

            text += Repeat(_symbols[i], (int)repetitions);
            number %= weight;
        }

        return number > 0
            ? null
            : text;
    }

    private static string Repeat(string symbol, int count)
    {
        return new StringBuilder().Insert(0, symbol, count).ToString();
    }
}
