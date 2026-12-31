using System;
using System.Globalization;
using System.Text;

namespace HyperText.Dom;

// How HTML reads and writes the numbers in attributes. White space in front of a number and any
// text behind it do not matter.
internal static class NumberRules
{
    // JavaScript uses an exponent for numbers outside of these limits.
    private const int MaximumPlainDigitCount = 21;
    private const int MinimumPlainPosition = -6;

    // The result is null if the text does not start with a number. A number that is too large
    // becomes the largest one.
    public static long? ParseInteger(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var position = SkipWhiteSpace(text);
        var isNegative = position < text.Length && text[position] is '-';
        if (position < text.Length && text[position] is '-' or '+')
        {
            position++;
        }

        if (position == text.Length || !char.IsAsciiDigit(text[position]))
        {
            return null;
        }

        var number = 0L;
        while (position < text.Length && char.IsAsciiDigit(text[position]))
        {
            // Every value beyond the limit of an int counts as too large anyway.
            number = long.Min((number * 10) + text[position] - '0', uint.MaxValue);
            position++;
        }

        return isNegative
            ? -number
            : number;
    }

    public static long? ParseNonNegativeInteger(string? text)
    {
        return ParseInteger(text) is { } number and >= 0
            ? number
            : null;
    }

    // The result is null if the text does not start with a number, or if the number is too large.
    public static double? ParseNumber(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var start = SkipWhiteSpace(text);
        var position = start;
        if (position < text.Length && text[position] is '-' or '+')
        {
            position++;
        }

        var firstDigit = position;
        position = SkipDigits(text, position);
        var hasDigits = position > firstDigit;
        if (position < text.Length && text[position] is '.')
        {
            // The digits after the point can be missing, but only if there are some in front of it.
            var end = SkipDigits(text, position + 1);
            if (!hasDigits && end == position + 1)
            {
                return null;
            }

            position = end;
        }
        else if (!hasDigits)
        {
            return null;
        }

        position = SkipExponent(text, position);
        var number = double.Parse(text.AsSpan(start, position - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        return double.IsFinite(number)
            ? number
            : null;
    }

    // Whether the text is a number and nothing else. In contrast to the method above, a plus sign
    // or a point at the end is not valid.
    public static bool IsNumber(string text)
    {
        if (ParseNumber(text) is null || AsciiWhiteSpace.Contains(text[0]) || text[0] is '+')
        {
            return false;
        }

        var start = text[0] is '-'
            ? 1
            : 0;
        var position = SkipDigits(text, start);
        if (position < text.Length && text[position] is '.')
        {
            var end = SkipDigits(text, position + 1);
            if (end == position + 1)
            {
                return false;
            }

            position = end;
        }

        return SkipExponent(text, position) == text.Length;
    }

    public static string Format(long number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }

    // The same text as in JavaScript, for example "1e+21".
    public static string Format(double number)
    {
        if (number == 0)
        {
            return "0";
        }

        if (!double.IsFinite(number))
        {
            return number.ToString(CultureInfo.InvariantCulture);
        }

        GetDigits(double.Abs(number), out var digits, out var pointPosition);
        var output = new StringBuilder();
        if (number < 0)
        {
            output.Append('-');
        }

        if (pointPosition is > MaximumPlainDigitCount or <= MinimumPlainPosition)
        {
            AppendWithExponent(output, digits, pointPosition - 1);
        }
        else if (pointPosition <= 0)
        {
            output.Append("0.").Append('0', -pointPosition).Append(digits);
        }
        else if (digits.Length <= pointPosition)
        {
            output.Append(digits).Append('0', pointPosition - digits.Length);
        }
        else
        {
            output.Append(digits, 0, pointPosition).Append('.').Append(digits, pointPosition, digits.Length - pointPosition);
        }

        return output.ToString();
    }

    private static void AppendWithExponent(StringBuilder output, string digits, int exponent)
    {
        output.Append(digits[0]);
        if (digits.Length > 1)
        {
            output.Append('.').Append(digits, 1, digits.Length - 1);
        }

        output.Append('e');
        if (exponent > 0)
        {
            output.Append('+');
        }

        output.Append(CultureInfo.InvariantCulture, $"{exponent}");
    }

    // Separates the shortest exact form of a number into its digits and the position of the decimal
    // point among them.
    private static void GetDigits(double number, out string digits, out int pointPosition)
    {
        var text = number.ToString("R", CultureInfo.InvariantCulture);
        var exponentIndex = text.IndexOf('E', StringComparison.Ordinal);
        var exponent = 0;
        if (exponentIndex >= 0)
        {
            exponent = int.Parse(text.AsSpan(exponentIndex + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            text = text[..exponentIndex];
        }

        var pointIndex = text.IndexOf('.', StringComparison.Ordinal);
        var allDigits = text.Replace(".", "", StringComparison.Ordinal);
        var integerLength = pointIndex < 0
            ? text.Length
            : pointIndex;
        var significantDigits = allDigits.TrimStart('0');
        pointPosition = integerLength + exponent - (allDigits.Length - significantDigits.Length);
        digits = significantDigits.TrimEnd('0');
    }

    private static int SkipWhiteSpace(string text)
    {
        var position = 0;
        while (position < text.Length && AsciiWhiteSpace.Contains(text[position]))
        {
            position++;
        }

        return position;
    }

    private static int SkipDigits(string text, int position)
    {
        while (position < text.Length && char.IsAsciiDigit(text[position]))
        {
            position++;
        }

        return position;
    }

    // Returns the same position if the letter does not start an exponent.
    private static int SkipExponent(string text, int position)
    {
        if (position == text.Length || text[position] is not ('e' or 'E'))
        {
            return position;
        }

        var firstDigit = position + 1;
        if (firstDigit < text.Length && text[firstDigit] is '-' or '+')
        {
            firstDigit++;
        }

        var end = SkipDigits(text, firstDigit);
        return end > firstDigit
            ? end
            : position;
    }
}
