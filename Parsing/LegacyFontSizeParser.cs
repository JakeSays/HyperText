using System;
using System.Globalization;
using HyperText.Dom;

namespace HyperText.Parsing;

// Parses the size attribute of <font> by the rules of the HTML Standard. The result is a step from
// 1 to 7.
internal static class LegacyFontSizeParser
{
    private const int MinimumSize = 1;
    private const int MaximumSize = 7;

    // A value with a sign is relative to this one, not to the size of the text around the element.
    private const int BaseSize = 3;

    // The result is false for a value that is ignored.
    public static bool Parse(ReadOnlySpan<char> text, out int size)
    {
        size = BaseSize;
        var value = AsciiWhiteSpace.TrimStart(text);
        var sign = value is ['+' or '-', ..]
            ? value[0]
            : '\0';
        var digits = sign is '\0'
            ? value
            : value[1..];
        var length = digits.IndexOfAnyExceptInRange('0', '9');
        if (length >= 0)
        {
            digits = digits[..length];
        }

        if (digits.IsEmpty)
        {
            return false;
        }

        // A number that is too large for an integer counts as zero in Chromium.
        if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            number = 0;
        }

        // Larger numbers have the same result, and this one cannot overflow.
        number = Math.Min(number, MaximumSize);
        var result = sign switch
        {
            '+' => BaseSize + number,
            '-' => BaseSize - number,
            _ => number,
        };
        size = Math.Clamp(result, MinimumSize, MaximumSize);
        return true;
    }
}
