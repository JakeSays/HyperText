using System;

namespace HyperText.Parsing;

// Korean.
internal sealed class EucKrDecoder : MultiByteDecoder
{
    private const int CharactersPerLead = 190;

    protected override int DecodeCharacter(ReadOnlySpan<byte> bytes, CharacterBuffer output)
    {
        if (bytes[0] is not (>= 0x81 and <= 0xFE) || bytes.Length == 1)
        {
            return AppendInvalidByte(output);
        }

        var second = bytes[1];
        if (second is not (>= 0x41 and <= 0xFE))
        {
            return AppendInvalidPair(second, output);
        }

        var position = (bytes[0] - 0x81) * CharactersPerLead + second - 0x41;
        return AppendPair(EncodingIndex.EucKr, position, second, output);
    }
}
