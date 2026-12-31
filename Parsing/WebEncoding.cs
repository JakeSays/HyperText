using System;
using System.Text;

namespace HyperText.Parsing;

// One of the old encodings of the web, for code that needs .NET's class. The encodings of .NET have
// other tables.
internal sealed class WebEncoding : Encoding
{
    private const int MaximumBytesPerCharacter = 8;
    private const int EscapeSequenceLength = 3;
    private const int CustomCodePage = 0;

    private readonly CharacterEncoding _encoding;

    public override string WebName => EncodingLabels.GetName(_encoding);

    public override string EncodingName => WebName;

    public override bool IsSingleByte => CharacterEncoder.Create(_encoding) is SingleByteEncoder or UserDefinedEncoder;

    private WebEncoding(CharacterEncoding encoding)
        : base(CustomCodePage, EncoderFallback.ReplacementFallback, DecoderFallback.ReplacementFallback)
    {
        _encoding = encoding;
    }

    // The result is null for a label that browsers do not know either.
    public static Encoding? Find(string label)
    {
        return EncodingRegistry.FindEncoding(label) is { } encoding
            ? GetWebEncoding(encoding)
            : null;
    }

    public static Encoding GetWebEncoding(CharacterEncoding encoding)
    {
        if (encoding is CharacterEncoding.Utf8 or CharacterEncoding.Replacement)
        {
            return UTF8;
        }

        if (encoding is CharacterEncoding.Utf16LittleEndian)
        {
            return Unicode;
        }

        return encoding is CharacterEncoding.Utf16BigEndian
            ? BigEndianUnicode
            : new WebEncoding(encoding);
    }

    public override Encoder GetEncoder()
    {
        return new WebEncoder(_encoding, EncoderFallback);
    }

    public override int GetByteCount(char[] chars, int index, int count)
    {
        return Encode(chars.AsSpan(index, count)).Length;
    }

    public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
    {
        var result = Encode(chars.AsSpan(charIndex, charCount));
        result.CopyTo(bytes.AsSpan(byteIndex));
        return result.Length;
    }

    public override int GetCharCount(byte[] bytes, int index, int count)
    {
        return CharacterEncodingDecoder.Decode(_encoding, bytes.AsSpan(index, count)).Length;
    }

    public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
    {
        var result = CharacterEncodingDecoder.Decode(_encoding, bytes.AsSpan(byteIndex, byteCount));
        result.CopyTo(chars.AsSpan(charIndex));
        return result.Length;
    }

    public override int GetMaxByteCount(int charCount)
    {
        return (charCount * MaximumBytesPerCharacter * int.Max(EncoderFallback.MaxCharCount, 1)) + EscapeSequenceLength;
    }

    // A pair of bytes can stand for two characters.
    public override int GetMaxCharCount(int byteCount)
    {
        return byteCount + 1;
    }

    public override bool Equals(object? value)
    {
        return value is WebEncoding other
            && other._encoding == _encoding
            && other.EncoderFallback.Equals(EncoderFallback)
            && other.DecoderFallback.Equals(DecoderFallback);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_encoding, EncoderFallback, DecoderFallback);
    }

    private byte[] Encode(ReadOnlySpan<char> text)
    {
        var encoder = new WebEncoder(_encoding, EncoderFallback);
        return encoder.Encode(text, true);
    }
}
