using System;
using System.Globalization;
using System.Text;

namespace HyperText.Parsing;

// Parses the colors of old attributes such as bgcolor. Nearly every text is a color by these rules
// of the HTML Standard, even "chucknorris". The details that the standard leaves out follow
// Chromium.
internal static class LegacyColorParser
{
    private const string Transparent = "transparent";
    private const int MaximumDigitCount = 128;
    private const int ComponentCount = 3;

    // Only the end of each component counts, and only two digits of that.
    private const int MaximumSignificantLength = 8;
    private const int ResultLength = 2;

    // The result is false for a value that is ignored.
    public static bool Parse(ReadOnlySpan<char> text, out RgbColor color)
    {
        color = default;
        var value = TrimSpaces(text);

        // A value that consists of spaces is black, but an empty one is not a color.
        if (text.IsEmpty || Ascii.EqualsIgnoreCase(value, Transparent))
        {
            return false;
        }

        if (value is ['#', var red, var green, var blue] && char.IsAsciiHexDigit(red) && char.IsAsciiHexDigit(green) && char.IsAsciiHexDigit(blue))
        {
            color = new RgbColor(ParseComponent([red, red]), ParseComponent([green, green]), ParseComponent([blue, blue]));
            return true;
        }

        color = FindNamedColor(value) ?? ParseDigits(value);
        return true;
    }

    private static RgbColor? FindNamedColor(ReadOnlySpan<char> value)
    {
        if (value.Length > NamedColors.MaximumNameLength)
        {
            return null;
        }

        Span<char> lowercase = stackalloc char[NamedColors.MaximumNameLength];
        for (var i = 0; i < value.Length; i++)
        {
            lowercase[i] = char.IsAsciiLetterUpper(value[i])
                ? char.ToLowerInvariant(value[i])
                : value[i];
        }

        return NamedColors.Find(lowercase[..value.Length]);
    }

    // Everything that is not a hexadecimal digit counts as zero. The digits are then split into
    // three parts of equal length, with zeros added at the end if necessary.
    private static RgbColor ParseDigits(ReadOnlySpan<char> value)
    {
        var source = value is ['#', ..]
            ? value[1..]
            : value;
        if (source.Length > MaximumDigitCount)
        {
            source = source[..MaximumDigitCount];
        }

        Span<char> digits = stackalloc char[MaximumDigitCount + ComponentCount];
        digits.Fill('0');
        for (var i = 0; i < source.Length; i++)
        {
            if (char.IsAsciiHexDigit(source[i]))
            {
                digits[i] = source[i];
            }
        }

        var componentLength = Math.Max(1, (source.Length + ComponentCount - 1) / ComponentCount);
        var red = digits[..componentLength];
        var green = digits.Slice(componentLength, componentLength);
        var blue = digits.Slice(2 * componentLength, componentLength);

        // Zeros that all three parts start with are left out, so that the two digits with the
        // largest values count.
        var start = Math.Max(0, componentLength - MaximumSignificantLength);
        while (componentLength - start > ResultLength && red[start] is '0' && green[start] is '0' && blue[start] is '0')
        {
            start++;
        }

        var end = Math.Min(start + ResultLength, componentLength);
        return new RgbColor(ParseComponent(red[start..end]), ParseComponent(green[start..end]), ParseComponent(blue[start..end]));
    }

    private static byte ParseComponent(ReadOnlySpan<char> digits)
    {
        return byte.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    }

    // The standard only removes ASCII white space. Chromium also removes the vertical tab and the
    // wide Unicode spaces.
    private static ReadOnlySpan<char> TrimSpaces(ReadOnlySpan<char> text)
    {
        var start = 0;
        while (start < text.Length && IsSpace(text[start]))
        {
            start++;
        }

        var end = text.Length;
        while (end > start && IsSpace(text[end - 1]))
        {
            end--;
        }

        return text[start..end];
    }

    private static bool IsSpace(char character)
    {
        return character is ' ' or >= '\t' and <= '\r' or '\u1680' or >= '\u2000' and <= '\u200A' or '\u2028' or '\u205F' or '\u3000';
    }
}
