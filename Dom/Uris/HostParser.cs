using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Dom.Uris;

// Reads the host of a URI: a name, an IPv4 address in any of its old forms, or an IPv6 address.
internal static class HostParser
{
    private const string ForbiddenHostCharacters = "\0\t\n\r #/:<>?@[\\]^|";
    private const int PieceCount = 8;
    private const int PartCount = 4;
    private const int MaximumPart = 255;
    private const int MaximumPieceDigitCount = 4;
    private const int HexadecimalBase = 16;
    private const int DecimalBase = 10;
    private const int OctalBase = 8;
    private const int BitsPerByte = 8;

    private static readonly SearchValues<char> InvalidHostCharacters = SearchValues.Create(ForbiddenHostCharacters);
    private static readonly SearchValues<char> InvalidDomainCharacters = CreateInvalidDomainCharacters();

    // The result is false if the text is not a host. A scheme that is not special can have almost
    // anything as its host.
    public static bool Parse(string text, bool isSpecial, out string host)
    {
        host = "";
        if (text.StartsWith('['))
        {
            return text.EndsWith(']') && ParseVersion6(text.AsSpan(1, text.Length - 2), out host);
        }

        if (!isSpecial)
        {
            host = PercentEncoder.Controls.Encode(text);
            return !text.AsSpan().ContainsAny(InvalidHostCharacters);
        }

        var domain = Encoding.UTF8.GetString(PercentEncoder.Decode(Encoding.UTF8.GetBytes(text)));
        if (!DomainNames.ConvertToAscii(domain, out var asciiDomain) || asciiDomain is "" || asciiDomain.AsSpan().ContainsAny(InvalidDomainCharacters))
        {
            return false;
        }

        host = asciiDomain;
        return !EndsInNumber(asciiDomain) || ParseVersion4(asciiDomain, out host);
    }

    private static SearchValues<char> CreateInvalidDomainCharacters()
    {
        var characters = new StringBuilder(ForbiddenHostCharacters + "%\u007F");
        for (var control = '\0'; control < ' '; control++)
        {
            characters.Append(control);
        }

        return SearchValues.Create(characters.ToString());
    }

    private static bool EndsInNumber(string domain)
    {
        var parts = domain.Split('.');
        var last = parts[^1];
        if (last is "")
        {
            if (parts.Length == 1)
            {
                return false;
            }

            last = parts[^2];
        }

        return (last is not "" && !last.AsSpan().ContainsAnyExceptInRange('0', '9')) || ParseNumber(last, out _);
    }

    // The number can be decimal, octal or hexadecimal. A number that is far too large keeps the
    // largest value.
    private static bool ParseNumber(ReadOnlySpan<char> text, out ulong number)
    {
        number = 0;
        if (text.IsEmpty)
        {
            return false;
        }

        var numberBase = DecimalBase;
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            numberBase = HexadecimalBase;
            text = text[2..];
        }
        else if (text.Length > 1 && text[0] is '0')
        {
            numberBase = OctalBase;
            text = text[1..];
        }

        foreach (var character in text)
        {
            var digit = char.IsAsciiHexDigit(character)
                ? Convert.ToInt32(character.ToString(), HexadecimalBase)
                : numberBase;
            if (digit >= numberBase)
            {
                return false;
            }

            number = number > uint.MaxValue
                ? number
                : (number * (ulong)numberBase) + (ulong)digit;
        }

        return true;
    }

    private static bool ParseVersion4(string domain, out string host)
    {
        host = "";
        var parts = domain.Split('.');
        var count = parts[^1] is "" && parts.Length > 1
            ? parts.Length - 1
            : parts.Length;
        if (count > PartCount)
        {
            return false;
        }

        var address = 0UL;
        for (var i = 0; i < count; i++)
        {
            if (!ParseNumber(parts[i], out var number))
            {
                return false;
            }

            // The last number fills all remaining bytes.
            var remainingByteCount = PartCount - i;
            if (i < count - 1)
            {
                if (number > MaximumPart)
                {
                    return false;
                }

                address |= number << (BitsPerByte * (remainingByteCount - 1));
            }
            else if (number >= 1UL << (BitsPerByte * remainingByteCount))
            {
                return false;
            }
            else
            {
                address |= number;
            }
        }

        host = string.Create(
            CultureInfo.InvariantCulture,
            $"{(byte)(address >> 24)}.{(byte)(address >> 16)}.{(byte)(address >> 8)}.{(byte)address}");
        return true;
    }

    private static bool ParseVersion6(ReadOnlySpan<char> text, out string host)
    {
        host = "";
        var pieces = new List<int>();

        // Where "::" stands for as many zeros as are missing.
        var gapIndex = -1;
        var position = 0;
        if (text.StartsWith("::"))
        {
            position = 2;
            gapIndex = 0;
        }
        else if (text.IsEmpty || text[0] is ':')
        {
            return false;
        }

        while (position < text.Length)
        {
            if (pieces.Count == PieceCount)
            {
                return false;
            }

            if (text[position] is ':')
            {
                if (gapIndex >= 0)
                {
                    return false;
                }

                gapIndex = pieces.Count;
                position++;
                continue;
            }

            var start = position;
            while (position < text.Length && position - start < MaximumPieceDigitCount && char.IsAsciiHexDigit(text[position]))
            {
                position++;
            }

            if (position < text.Length && text[position] is '.')
            {
                if (position == start || !AddVersion4(text[start..], pieces))
                {
                    return false;
                }

                break;
            }

            if (position == start)
            {
                return false;
            }

            pieces.Add(int.Parse(text[start..position], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
            if (position == text.Length)
            {
                break;
            }

            // A single colon has to separate two pieces.
            if (text[position] is not ':' || position + 1 == text.Length)
            {
                return false;
            }

            position++;
        }

        if (gapIndex >= 0 && pieces.Count < PieceCount)
        {
            pieces.InsertRange(gapIndex, new int[PieceCount - pieces.Count]);
        }
        else if (gapIndex >= 0 || pieces.Count != PieceCount)
        {
            return false;
        }

        host = FormatVersion6(pieces);
        return true;
    }

    // The last two pieces can have the form of an IPv4 address, but only the usual one.
    private static bool AddVersion4(ReadOnlySpan<char> text, List<int> pieces)
    {
        if (pieces.Count > PieceCount - 2)
        {
            return false;
        }

        var parts = text.ToString().Split('.');
        if (parts.Length != PartCount)
        {
            return false;
        }

        var values = new int[PartCount];
        for (var i = 0; i < PartCount; i++)
        {
            var part = parts[i];
            if (part.Length is 0 or > 3 || part.AsSpan().ContainsAnyExceptInRange('0', '9') || (part.Length > 1 && part[0] is '0'))
            {
                return false;
            }

            values[i] = int.Parse(part, CultureInfo.InvariantCulture);
            if (values[i] > MaximumPart)
            {
                return false;
            }
        }

        pieces.Add((values[0] << BitsPerByte) | values[1]);
        pieces.Add((values[2] << BitsPerByte) | values[3]);
        return true;
    }

    // The longest row of zeros becomes "::", if it has at least two of them.
    private static string FormatVersion6(List<int> pieces)
    {
        var longestStart = -1;
        var longestLength = 1;
        for (var i = 0; i < pieces.Count; i++)
        {
            var end = i;
            while (end < pieces.Count && pieces[end] == 0)
            {
                end++;
            }

            if (end - i > longestLength)
            {
                longestStart = i;
                longestLength = end - i;
            }

            i = int.Max(i, end - 1);
        }

        var output = new StringBuilder("[");
        for (var i = 0; i < pieces.Count; i++)
        {
            if (i == longestStart)
            {
                var separator = i == 0
                    ? "::"
                    : ":";
                output.Append(separator);
                i += longestLength - 1;
                continue;
            }

            output.Append(CultureInfo.InvariantCulture, $"{pieces[i]:x}");
            if (i < pieces.Count - 1)
            {
                output.Append(':');
            }
        }

        return output.Append(']').ToString();
    }
}
