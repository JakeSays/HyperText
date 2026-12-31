using System;

namespace HyperText.Parsing;

// Simplified Chinese. The standard uses this decoder for GBK too.
internal sealed class Gb18030Decoder : MultiByteDecoder
{
    private const int CharactersPerLead = 190;
    private const int LongSequenceLength = 4;

    protected override int DecodeCharacter(ReadOnlySpan<byte> bytes, CharacterBuffer output)
    {
        var first = bytes[0];
        if (first is 0x80)
        {
            output.Append('\u20AC');
            return 1;
        }

        if (first is 0xFF || bytes.Length == 1)
        {
            return AppendInvalidByte(output);
        }

        var second = bytes[1];
        if (IsDigit(second))
        {
            return DecodeLongSequence(bytes, output);
        }

        if (second is not (>= 0x40 and <= 0x7E or >= 0x80 and <= 0xFE))
        {
            return AppendInvalidPair(second, output);
        }

        var offset = second < 0x7F
            ? 0x40
            : 0x41;
        var position = (first - 0x81) * CharactersPerLead + second - offset;
        return AppendPair(EncodingIndex.Gb18030, position, second, output);
    }

    // The second and the fourth byte are ASCII digits, so in an invalid sequence they stand for
    // themselves.
    private static int DecodeLongSequence(ReadOnlySpan<byte> bytes, CharacterBuffer output)
    {
        var hasThird = bytes.Length > 2;
        if (hasThird && bytes[2] is not (>= 0x81 and <= 0xFE))
        {
            return AppendInvalidByte(output);
        }

        // The end of the input in the middle of a sequence is a single error.
        if (bytes.Length < LongSequenceLength)
        {
            output.Append(HtmlTokenizer.ReplacementCharacter);
            return bytes.Length;
        }

        if (!IsDigit(bytes[3]))
        {
            return AppendInvalidByte(output);
        }

        // For a position that lacks a character, the result is U+FFFD.
        var position = (((bytes[0] - 0x81) * 10 + bytes[1] - 0x30) * 126 + bytes[2] - 0x81) * 10 + bytes[3] - 0x30;
        Gb18030Ranges.Find(position, out var character);
        output.Append(character);
        return LongSequenceLength;
    }

    private static bool IsDigit(byte value)
    {
        return value is >= 0x30 and <= 0x39;
    }
}
