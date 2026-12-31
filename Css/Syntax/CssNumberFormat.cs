using System;
using System.Globalization;
using System.Text;

namespace HyperText.Css.Syntax;

// Turns numbers into text. JavaScript has the same format, for example "1e+30" and "0.00001".
internal static class CssNumberFormat
{
    // Browsers show most values of properties with this precision.
    public const int UsualDigitCount = 6;

    private const int MaximumDigitCount = 17;

    // From this position of the decimal point on, the shortest form has an exponent.
    private const int MaximumPlainPosition = 21;
    private const int MinimumPlainPosition = -6;

    // In C, an exponent starts earlier for small numbers.
    private const int MinimumGeneralPosition = -4;

    // Appends the shortest text that stands for exactly this number.
    public static void AppendShortest(StringBuilder output, double number)
    {
        if (number == 0)
        {
            output.Append('0');
            return;
        }

        // The scientific format of .NET does not have a shortest form, but the usual one contains
        // the same digits.
        var text = double.Abs(number).ToString("R", CultureInfo.InvariantCulture);
        Span<char> digits = stackalloc char[MaximumDigitCount];
        ReadDigits(text, digits, out var digitCount, out var pointPosition);
        AppendSign(output, number);
        AppendDigits(output, digits[..digitCount], pointPosition, pointPosition is > MaximumPlainPosition or <= MinimumPlainPosition);
    }

    // Appends the number with a limited count of digits, as "%g" does in C, for example "1e+10" and
    // "1.5e-05". A number in the middle of two possible results becomes the one whose last digit is
    // even.
    public static void AppendGeneral(StringBuilder output, double number, int digitCount)
    {
        if (number == 0)
        {
            output.Append('0');
            return;
        }

        Span<char> allDigits = stackalloc char[digitCount];
        ReadScientific(double.Abs(number), allDigits, out var pointPosition);
        AppendSign(output, number);
        var digits = allDigits.TrimEnd('0');
        var hasExponent = pointPosition > digitCount || pointPosition <= MinimumGeneralPosition;
        if (!hasExponent)
        {
            AppendDigits(output, digits, pointPosition, false);
            return;
        }

        output.Append(digits[0]);
        if (digits.Length > 1)
        {
            output.Append('.').Append(digits[1..]);
        }

        var exponent = pointPosition - 1;
        output.Append(CultureInfo.InvariantCulture, $"e{exponent:+00;-00}");
    }

    // Appends the number with a limited count of digits, as "toPrecision" does in JavaScript. A
    // number in the middle of two possible results becomes the larger one. Zeros at the end of a
    // fraction disappear. Chromium has this format for colors and tokens.
    public static void AppendRounded(StringBuilder output, double number, int digitCount)
    {
        if (number == 0)
        {
            output.Append('0');
            return;
        }

        // The other digits show whether the number is exactly in the middle.
        const int ExactDigitCount = 40;
        Span<char> exactDigits = stackalloc char[ExactDigitCount];
        ReadScientific(double.Abs(number), exactDigits, out var pointPosition);
        var digits = exactDigits[..digitCount];
        var isMiddle = exactDigits[digitCount] is '5' && !exactDigits[(digitCount + 1)..].ContainsAnyExcept('0');
        if (isMiddle && (digits[^1] - '0') % 2 == 0)
        {
            // The usual rounding would keep the even digit.
            digits[^1]++;
        }
        else
        {
            ReadScientific(double.Abs(number), digits, out pointPosition);
        }

        AppendSign(output, number);

        // Chromium keeps the zeros of a fraction in front of an exponent.
        var hasExponent = pointPosition > digitCount || pointPosition <= MinimumPlainPosition;
        var significantDigits = hasExponent
            ? digits
            : digits.TrimEnd('0');
        AppendDigits(output, significantDigits, pointPosition, hasExponent);
    }

    private static void AppendSign(StringBuilder output, double number)
    {
        if (number < 0)
        {
            output.Append('-');
        }
    }

    // The point is that many digits after the start of the digits. The position can be negative.
    private static void AppendDigits(StringBuilder output, ReadOnlySpan<char> digits, int pointPosition, bool hasExponent)
    {
        if (hasExponent)
        {
            output.Append(digits[0]);
            if (digits.Length > 1)
            {
                output.Append('.').Append(digits[1..]);
            }

            var sign = pointPosition > 0
                ? "+"
                : "";
            output.Append(CultureInfo.InvariantCulture, $"e{sign}{pointPosition - 1}");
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
            output.Append(digits[..pointPosition]).Append('.').Append(digits[pointPosition..]);
        }
    }

    // Reads text such as "120", "0.0012" or "1.2E-05".
    private static void ReadDigits(string text, Span<char> digits, out int digitCount, out int pointPosition)
    {
        var exponentIndex = text.IndexOf('E', StringComparison.Ordinal);
        var mantissa = exponentIndex < 0
            ? text.AsSpan()
            : text.AsSpan(0, exponentIndex);
        var exponent = exponentIndex < 0
            ? 0
            : int.Parse(text.AsSpan(exponentIndex + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        var pointIndex = mantissa.IndexOf('.');
        var integerLength = pointIndex < 0
            ? mantissa.Length
            : pointIndex;
        pointPosition = exponent + integerLength;
        digitCount = 0;
        foreach (var character in mantissa.TrimEnd('0'))
        {
            if (character is '.')
            {
                continue;
            }

            if (character is '0' && digitCount == 0)
            {
                // A zero in front of the first digit only moves the decimal point.
                pointPosition--;
                continue;
            }

            digits[digitCount] = character;
            digitCount++;
        }
    }

    // Finds as many digits as fit. The last one is rounded.
    private static void ReadScientific(double number, Span<char> digits, out int pointPosition)
    {
        // The text looks like "1.23457E+006".
        var text = number.ToString($"E{digits.Length - 1}", CultureInfo.InvariantCulture);
        var exponentIndex = text.IndexOf('E', StringComparison.Ordinal);
        pointPosition = int.Parse(text.AsSpan(exponentIndex + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) + 1;
        digits[0] = text[0];
        if (digits.Length > 1)
        {
            text.AsSpan(2, digits.Length - 1).CopyTo(digits[1..]);
        }
    }
}
