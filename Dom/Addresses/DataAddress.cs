using System;
using System.Buffers;
using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace HyperText.Dom.Addresses;

// An address that contains a file, such as "data:image/png;base64,iVBOR…". The rules are those of the Fetch standard.
internal static class DataAddress
{
    private const string Scheme = "data:";
    private const string Base64Mark = "base64";
    private const string SvgType = "image/svg+xml";
    private const string CharsetMark = "charset=";

    public static bool IsData(string address)
    {
        return address.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase);
    }

    // Whether the address tells that its content is an SVG image. Browsers do not look at the content for this.
    public static bool HasSvgType(string address)
    {
        return FindMediaType(address).Equals(SvgType, StringComparison.OrdinalIgnoreCase);
    }

    // The type of the content, such as "image/png". The result is empty if the address does not define it.
    public static string FindMediaType(string address)
    {
        var separator = address.IndexOfAny([';', ',']);
        return IsData(address) && separator > 0
            ? address[Scheme.Length..separator].Trim(' ')
            : "";
    }

    // The encoding of a text, as in "data:text/css;charset=utf-8,…", or null
    public static string? FindCharset(string address)
    {
        var separator = address.IndexOf(',');
        if (!IsData(address) || separator < 0)
        {
            return null;
        }

        var type = address.AsSpan(Scheme.Length, separator - Scheme.Length);
        foreach (var range in type.Split(';'))
        {
            var part = type[range].Trim(' ');
            if (part.StartsWith(CharsetMark, StringComparison.OrdinalIgnoreCase))
            {
                return part[CharsetMark.Length..].Trim('"').ToString();
            }
        }

        return null;
    }

    // Returns null if the address is not valid.
    public static byte[]? FindContent(string address)
    {
        var separator = address.IndexOf(',');
        if (!IsData(address) || separator < 0)
        {
            return null;
        }

        // A part after "#" does not belong to the content.
        var end = address.IndexOf('#', separator);
        var body = end < 0
            ? address.AsSpan(separator + 1)
            : address.AsSpan(separator + 1, end - separator - 1);
        var content = Unescape(body);
        var type = address.AsSpan(Scheme.Length, separator - Scheme.Length).TrimEnd(' ');
        var isBase64 = type.EndsWith(Base64Mark, StringComparison.OrdinalIgnoreCase)
            && type[..^Base64Mark.Length].TrimEnd(' ').EndsWith(";");
        return isBase64
            ? DecodeBase64(content)
            : content;
    }

    // Replaces "%20" and the like with the bytes that they stand for.
    private static byte[] Unescape(ReadOnlySpan<char> text)
    {
        const int EscapeLength = 3;
        var output = new ArrayBufferWriter<byte>(text.Length + 1);
        while (!text.IsEmpty)
        {
            var isEscape = text.Length >= EscapeLength
                && text[0] == '%'
                && char.IsAsciiHexDigit(text[1])
                && char.IsAsciiHexDigit(text[2]);
            if (isEscape)
            {
                output.Write([byte.Parse(text[1..EscapeLength], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)]);
                text = text[EscapeLength..];
                continue;
            }

            var next = text[1..].IndexOf('%');
            var length = next < 0
                ? text.Length
                : next + 1;
            Encoding.UTF8.GetBytes(text[..length], output);
            text = text[length..];
        }

        return output.WrittenSpan.ToArray();
    }

    // Spaces are allowed everywhere, and the signs at the end can be missing.
    private static byte[]? DecodeBase64(byte[] content)
    {
        const int GroupLength = 4;
        const byte Filler = (byte)'=';
        var characters = new ArrayBufferWriter<byte>(content.Length + GroupLength);
        foreach (var character in content)
        {
            if (character is not ((byte)' ' or (byte)'\t' or (byte)'\n' or (byte)'\f' or (byte)'\r'))
            {
                characters.Write([character]);
            }
        }

        var length = characters.WrittenSpan.TrimEnd(Filler).Length;
        var text = characters.WrittenSpan[..length];
        if (length % GroupLength == 1)
        {
            return null;
        }

        var complete = new byte[(length + GroupLength - 1) / GroupLength * GroupLength];
        complete.AsSpan().Fill(Filler);
        text.CopyTo(complete);
        var output = new byte[Base64.GetMaxDecodedFromUtf8Length(complete.Length)];
        return Base64.DecodeFromUtf8(complete, output, out _, out var written) is OperationStatus.Done
            ? output[..written]
            : null;
    }
}
