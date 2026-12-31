using System;
using System.Text;
using System.Text.Unicode;

namespace HyperText.Parsing;

/// <summary>Turns the bytes of an HTML message into text.</summary>
/// <remarks>
/// All encodings of browsers are supported, with the same result for invalid bytes. Those become
/// U+FFFD.
/// </remarks>
public static class HtmlDecoder
{
    private const byte Escape = 0x1B;

    /// <summary>Finds the encoding of a message and decodes it.</summary>
    /// <param name="bytes">
    /// The content of the message part, after its transfer encoding was removed.
    /// </param>
    /// <param name="charset">
    /// The charset parameter of the part's content type, or null if it is missing. A byte order
    /// mark overrides it, and a label that browsers do not know is ignored. Then the encoding comes
    /// from the markup itself.
    /// </param>
    /// <param name="hints">
    /// What the host knows about the origin of the message, or null. This only has an effect if the
    /// encoding is not declared anywhere.
    /// </param>
    /// <returns>The text and the encoding.</returns>
    public static HtmlDecodeResult Decode(ReadOnlySpan<byte> bytes, string? charset, EncodingHints? hints = null)
    {
        var encoding = EncodingEvidence.FindMark(bytes, out var markLength)
            ?? EncodingEvidence.FindCharset(bytes, charset)
            ?? EncodingEvidence.FindWideXmlDeclaration(bytes)
            ?? FindEncodingInMarkup(bytes)
            ?? FindProbableEncoding(bytes, hints);
        return HtmlDecodeResult.Decode(bytes[markLength..], encoding);
    }

    private static CharacterEncoding? FindEncodingInMarkup(ReadOnlySpan<byte> bytes)
    {
        // Tags consist of ASCII characters, so any encoding that contains those is good enough to
        // find them.
        var markup = Encoding.Latin1.GetString(bytes);
        return MetaCharsetScanner.FindEncoding(markup) ?? XmlDeclarationReader.FindEncoding(markup);
    }

    // Text in another encoding is almost never valid UTF-8 by accident. Browsers do not check that,
    // so that authors notice the missing declaration. The reader of a message cannot fix it.
    private static CharacterEncoding FindProbableEncoding(ReadOnlySpan<byte> bytes, EncodingHints? hints)
    {
        if (!Utf8.IsValid(bytes))
        {
            return EncodingDetector.Detect(bytes, hints) ?? DefaultEncodingTable.Find(hints);
        }

        // ISO-2022-JP consists of ASCII characters, but only its escape sequences contain this one.
        // Browsers have stopped to detect it, because scripts could hide in it. Scripts do not run
        // here.
        var isJapanese = bytes.Contains(Escape) && EncodingDetector.Detect(bytes, hints) is CharacterEncoding.Iso2022Jp;
        return isJapanese
            ? CharacterEncoding.Iso2022Jp
            : CharacterEncoding.Utf8;
    }
}
