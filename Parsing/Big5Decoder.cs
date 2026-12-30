using System;

namespace HyperText.Parsing;

// Traditional Chinese, with the characters for Hong Kong.
internal sealed class Big5Decoder : MultiByteDecoder
{
    private const int CharactersPerLead = 157;

    protected override int DecodeCharacter(ReadOnlySpan<byte> bytes, CharacterBuffer output)
    {
        if (bytes[0] is not (>= 0x81 and <= 0xFE) || bytes.Length == 1)
        {
            return AppendInvalidByte(output);
        }

        var second = bytes[1];
        if (second is not (>= 0x40 and <= 0x7E or >= 0xA1 and <= 0xFE))
        {
            return AppendInvalidPair(second, output);
        }

        var offset = second < 0x7F
            ? 0x40
            : 0x62;
        var position = (bytes[0] - 0x81) * CharactersPerLead + second - offset;

        // Four pairs stand for a letter with a combining accent.
        var combination = position switch
        {
            1133 => "\u00CA\u0304",
            1135 => "\u00CA\u030C",
            1164 => "\u00EA\u0304",
            1166 => "\u00EA\u030C",
            _ => "",
        };
        if (combination is not "")
        {
            output.Append(combination);
            return 2;
        }

        return AppendPair(EncodingIndex.Big5, position, second, output);
    }
}
