using System;
using System.Text;
using HyperText.Dom;

namespace HyperText.Parsing;

/// <summary>
/// The text that <see cref="HtmlDecoder" /> or <see cref="XmlDecoder" /> produced.
/// </summary>
public sealed class HtmlDecodeResult
{
    /// <summary>
    /// The text, ready for <see cref="HtmlParser" /> or <see cref="XmlParser" />.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// The encoding of the bytes, by its name in the Encoding Standard, such as <c>UTF-8</c> or
    /// <c>windows-1252</c>.
    /// </summary>
    public string EncodingName { get; }

    /// <summary>
    /// The same encoding as an object, for <see cref="Document.Encoding" />. The URIs of links in
    /// old pages depend on it.
    /// </summary>
    public Encoding Encoding { get; }

    private HtmlDecodeResult(string text, string encodingName, Encoding encoding)
    {
        Text = text;
        EncodingName = encodingName;
        Encoding = encoding;
    }

    internal static HtmlDecodeResult Decode(ReadOnlySpan<byte> bytes, CharacterEncoding encoding)
    {
        var text = CharacterEncodingDecoder.Decode(encoding, bytes);
        return new HtmlDecodeResult(text, EncodingLabels.GetName(encoding), WebEncoding.GetWebEncoding(encoding));
    }
}
