using System;
using System.Globalization;

namespace HyperText.Fuzzer.Styles;

// Compares the text of a style sheet with the text of the style sheet that the parser creates from
// it. Both have to be equal, with a few exceptions that browsers have as well.
internal sealed class StyleTextComparer
{
    // How much of two different texts appears in the description of a problem.
    private const int ContextLength = 100;

    private readonly int _maximumBlockDepth;

    public StyleTextComparer(int maximumBlockDepth)
    {
        _maximumBlockDepth = maximumBlockDepth;
    }

    // Returns null if the texts have the same meaning.
    public string? FindProblem(string first, string second)
    {
        // The parser leaves out everything beyond the limit.
        var isEqual = first == second
            || HasHugeNumber(first)
            || CountLevels(first) >= _maximumBlockDepth
            || HasOnlyOtherCalculations(first, second);
        if (isEqual)
        {
            return null;
        }

        var index = first.AsSpan().CommonPrefixLength(second);
        return $"""
            The text has another meaning than the original.
            Before: {GetContext(first, index)}
            After:  {GetContext(second, index)}
            """;
    }

    // The parser limits the numbers in the text, but the result of a calculation can be larger.
    private static bool HasHugeNumber(string text)
    {
        const string Exponent = "e+";
        const int MaximumExponent = 37;
        var rest = text.AsSpan();
        while (rest.IndexOf(Exponent) is var index && index >= 0)
        {
            rest = rest[(index + Exponent.Length)..];
            var length = rest.IndexOfAnyExceptInRange('0', '9');
            var digits = length < 0
                ? rest
                : rest[..length];
            if (int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > MaximumExponent)
            {
                return true;
            }
        }

        return false;
    }

    private static int CountLevels(string text)
    {
        var depth = 0;
        var maximumDepth = 0;
        foreach (var character in text)
        {
            if (character is '{' or '(' or '[')
            {
                depth++;
                maximumDepth = Math.Max(maximumDepth, depth);
            }
            else if (character is '}' or ')' or ']')
            {
                depth--;
            }
        }

        return maximumDepth;
    }

    // The text of a calculation lacks some parentheses, so the parser can combine more of its
    // numbers the second time.
    private static bool HasOnlyOtherCalculations(string first, string second)
    {
        var firstParts = first.Split(';');
        var secondParts = second.Split(';');
        if (firstParts.Length != secondParts.Length)
        {
            return false;
        }

        for (var i = 0; i < firstParts.Length; i++)
        {
            var hasCalculation = firstParts[i].Contains("calc(", StringComparison.Ordinal) && GetName(firstParts[i]) == GetName(secondParts[i]);
            if (firstParts[i] != secondParts[i] && !hasCalculation)
            {
                return false;
            }
        }

        return true;
    }

    private static string GetName(string declaration)
    {
        return declaration.Split(':')[0];
    }

    private static string GetContext(string text, int index)
    {
        var start = Math.Max(0, index - ContextLength);
        var end = Math.Min(text.Length, index + ContextLength);
        return text[start..end].ReplaceLineEndings(" ");
    }
}
