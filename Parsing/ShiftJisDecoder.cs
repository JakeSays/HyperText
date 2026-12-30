using System;

namespace HyperText.Parsing;

// Japanese, in the variant of Windows.
internal sealed class ShiftJisDecoder : MultiByteDecoder
{
    private const int CharactersPerLead = 188;
    private const char FirstHalfwidthKatakana = '\uFF61';

    // Positions that Windows reserves for characters that a user defines.
    private const int FirstPrivatePosition = 8_836;
    private const int LastPrivatePosition = 10_715;
    private const char FirstPrivateCharacter = '\uE000';

    protected override int DecodeCharacter(ReadOnlySpan<byte> bytes, CharacterBuffer output)
    {
        var first = bytes[0];
        if (first is 0x80)
        {
            output.Append('\u0080');
            return 1;
        }

        if (first is >= 0xA1 and <= 0xDF)
        {
            output.Append((char)(FirstHalfwidthKatakana + first - 0xA1));
            return 1;
        }

        if (first is not (>= 0x81 and <= 0x9F or >= 0xE0 and <= 0xFC) || bytes.Length == 1)
        {
            return AppendInvalidByte(output);
        }

        var second = bytes[1];
        if (second is not (>= 0x40 and <= 0x7E or >= 0x80 and <= 0xFC))
        {
            return AppendInvalidPair(second, output);
        }

        var offset = second < 0x7F
            ? 0x40
            : 0x41;
        var leadOffset = first < 0xA0
            ? 0x81
            : 0xC1;
        var position = (first - leadOffset) * CharactersPerLead + second - offset;
        if (position is >= FirstPrivatePosition and <= LastPrivatePosition)
        {
            output.Append((char)(FirstPrivateCharacter + position - FirstPrivatePosition));
            return 2;
        }

        return AppendPair(EncodingIndex.Jis0208, position, second, output);
    }
}
