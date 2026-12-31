using System;
using System.Text;

namespace HyperText.Parsing;

/// <summary>Turns the bytes of an XML document into text.</summary>
/// <remarks>
/// Unlike for HTML, nothing is guessed: if every declaration is missing, the encoding is UTF-8.
/// Invalid bytes become U+FFFD, as in browsers.
/// </remarks>
public static class XmlDecoder
{
    // An XML declaration is always at the start, and much shorter than this.
    private const int MaximumDeclarationLength = 1024;

    /// <summary>Finds the encoding of a document and decodes it.</summary>
    /// <param name="bytes">The content of the document.</param>
    /// <param name="charset">
    /// The charset parameter of the content type, or null if it is missing. A byte order mark
    /// overrides it, and a label that browsers do not know is ignored. Then the encoding comes from
    /// the XML declaration.
    /// </param>
    /// <returns>The text and the encoding.</returns>
    public static HtmlDecodeResult Decode(ReadOnlySpan<byte> bytes, string? charset)
    {
        var encoding = EncodingEvidence.FindMark(bytes, out var markLength)
            ?? EncodingEvidence.FindCharset(bytes, charset)
            ?? EncodingEvidence.FindWideXmlDeclaration(bytes)
            ?? FindDeclaredEncoding(bytes)
            ?? CharacterEncoding.Utf8;
        return HtmlDecodeResult.Decode(bytes[markLength..], encoding);
    }

    private static CharacterEncoding? FindDeclaredEncoding(ReadOnlySpan<byte> bytes)
    {
        var length = Math.Min(bytes.Length, MaximumDeclarationLength);

        // The declaration consists of ASCII characters, so any encoding that contains those is good
        // enough to read it.
        return XmlDeclarationReader.FindEncoding(Encoding.Latin1.GetString(bytes[..length]));
    }
}
