namespace HyperText.Parsing;

/// <summary>
/// What a host knows about the origin of a message whose encoding is not declared.
/// </summary>
/// <remarks>
/// <see cref="HtmlDecoder" /> guesses such an encoding from the bytes. The hints help with short
/// texts, because many encodings are possible there. They change nothing if the encoding is
/// declared or the text is valid UTF-8.
/// </remarks>
public sealed class EncodingHints
{
    /// <summary>
    /// The domain that the message is from, such as <c>example.co.jp</c>. Only the part after the
    /// last dot counts.
    /// </summary>
    public string? Domain { get; }

    /// <summary>The language of the reader, as a tag such as <c>ja</c> or <c>pt-BR</c>.</summary>
    public string? Language { get; }

    /// <summary>
    /// The encoding of the document around this one, for example around a frame. All labels of the
    /// Encoding Standard are possible, such as <see cref="HtmlDecodeResult.EncodingName" />.
    /// </summary>
    public string? OuterEncoding { get; }

    /// <summary>Creates hints. Each of them is optional.</summary>
    /// <param name="domain">The value for <see cref="Domain" />.</param>
    /// <param name="language">The value for <see cref="Language" />.</param>
    /// <param name="outerEncoding">The value for <see cref="OuterEncoding" />.</param>
    public EncodingHints(string? domain = null, string? language = null, string? outerEncoding = null)
    {
        Domain = domain;
        Language = language;
        OuterEncoding = outerEncoding;
    }
}
