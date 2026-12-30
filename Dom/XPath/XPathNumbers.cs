using System;
using System.Globalization;

namespace HyperText.Dom.XPath;

// Converts numbers by the rules of XPath, which never uses an exponent.
internal static class XPathNumbers
{
    private const char Exponent = 'E';

    // The text consists of digits with an optional decimal point, a minus sign in front and white space around them. Everything
    // else is not a number.
    public static double Parse(string text)
    {
        var number = text.AsSpan().Trim(" \t\n\r");
        var digits = number is ['-', ..]
            ? number[1..]
            : number;
        return IsNumber(digits)
            ? double.Parse(number, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)
            : double.NaN;
    }

    // At least one digit is necessary, on any side of the point.
    public static bool IsNumber(ReadOnlySpan<char> text)
    {
        var length = GetNumberLength(text);
        return length > 0 && length == text.Length;
    }

    // The result is 0 if the text does not start with a number.
    public static int GetNumberLength(ReadOnlySpan<char> text)
    {
        var length = CountDigits(text);
        if (length == text.Length || text[length] is not '.')
        {
            return length;
        }

        var fractionLength = CountDigits(text[(length + 1)..]);
        return length + fractionLength == 0
            ? 0
            : length + 1 + fractionLength;
    }

    public static string Format(double number)
    {
        if (double.IsNaN(number))
        {
            return "NaN";
        }

        if (double.IsInfinity(number))
        {
            return number > 0
                ? "Infinity"
                : "-Infinity";
        }

        // This includes the negative zero.
        if (number == 0)
        {
            return "0";
        }

        var text = number.ToString(CultureInfo.InvariantCulture);
        var exponentIndex = text.IndexOf(Exponent);
        return exponentIndex < 0
            ? text
            : MovePoint(text.AsSpan(..exponentIndex), int.Parse(text.AsSpan(exponentIndex + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture));
    }

    // The closest integer. If two are equally close, this is the greater one, unlike in .NET.
    public static double Round(double number)
    {
        var floor = Math.Floor(number);
        var rounded = number - floor < 0.5
            ? floor
            : Math.Ceiling(number);

        // A small negative number becomes the negative zero.
        return rounded == 0 && double.IsNegative(number)
            ? double.NegativeZero
            : rounded;
    }

    private static int CountDigits(ReadOnlySpan<char> text)
    {
        var length = text.IndexOfAnyExceptInRange('0', '9');
        return length < 0
            ? text.Length
            : length;
    }

    // Replaces an exponent by zeros.
    private static string MovePoint(ReadOnlySpan<char> mantissa, int exponent)
    {
        var sign = mantissa is ['-', ..]
            ? "-"
            : "";
        var digits = mantissa[sign.Length..].ToString().Replace(".", "");
        var pointIndex = 1 + exponent;
        if (pointIndex <= 0)
        {
            return $"{sign}0.{new string('0', -pointIndex)}{digits}";
        }

        return pointIndex >= digits.Length
            ? $"{sign}{digits.PadRight(pointIndex, '0')}"
            : $"{sign}{digits[..pointIndex]}.{digits[pointIndex..]}";
    }
}
