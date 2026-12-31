using System;
using System.Text;

namespace HyperText.Parsing;

// The places outside of the actual markup that contain its encoding. They are the same for HTML and
// XML.
internal static class EncodingEvidence
{
    private const byte Escape = 0x1B;

    private static ReadOnlySpan<byte> Utf8Mark => [0xEF, 0xBB, 0xBF];

    private static ReadOnlySpan<byte> Utf16BigEndianMark => [0xFE, 0xFF];

    private static ReadOnlySpan<byte> Utf16LittleEndianMark => [0xFF, 0xFE];

    // The start of an XML declaration in UTF-16.
    private static ReadOnlySpan<byte> BigEndianXmlStart => [0, (byte)'<', 0, (byte)'?', 0, (byte)'x'];

    private static ReadOnlySpan<byte> LittleEndianXmlStart => [(byte)'<', 0, (byte)'?', 0, (byte)'x', 0];

    // Finds the encoding of a byte order mark.
    public static CharacterEncoding? FindMark(ReadOnlySpan<byte> bytes, out int markLength)
    {
        markLength = 0;
        if (bytes.StartsWith(Utf8Mark))
        {
            markLength = Utf8Mark.Length;
            return CharacterEncoding.Utf8;
        }

        if (bytes.StartsWith(Utf16BigEndianMark))
        {
            markLength = Utf16BigEndianMark.Length;
            return CharacterEncoding.Utf16BigEndian;
        }

        if (bytes.StartsWith(Utf16LittleEndianMark))
        {
            markLength = Utf16LittleEndianMark.Length;
            return CharacterEncoding.Utf16LittleEndian;
        }

        return null;
    }

    public static CharacterEncoding? FindCharset(ReadOnlySpan<byte> bytes, string? charset)
    {
        // Mail programs use US-ASCII as the default for parts that they have not looked at. If the
        // bytes prove the label wrong, the markup knows better. Browsers read such a page as
        // windows-1252.
        var isFalse = IsAsciiLabel(charset) && (!Ascii.IsValid(bytes) || bytes.Contains(Escape));
        return isFalse
            ? null
            : EncodingRegistry.FindEncoding(charset);
    }

    public static CharacterEncoding? FindWideXmlDeclaration(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(BigEndianXmlStart))
        {
            return CharacterEncoding.Utf16BigEndian;
        }

        return bytes.StartsWith(LittleEndianXmlStart)
            ? CharacterEncoding.Utf16LittleEndian
            : null;
    }

    private static bool IsAsciiLabel(string? charset)
    {
        var label = charset.AsSpan().Trim();
        return label.Equals("us-ascii", StringComparison.OrdinalIgnoreCase)
            || label.Equals("ascii", StringComparison.OrdinalIgnoreCase)
            || label.Equals("ansi_x3.4-1968", StringComparison.OrdinalIgnoreCase);
    }
}
