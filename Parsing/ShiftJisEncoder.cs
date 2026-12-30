using System;
using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// Japanese, in the variant of Windows.
internal sealed class ShiftJisEncoder : JapaneseEncoder
{
    private const int CharactersPerLead = 188;
    private const int FirstControlCharacter = 0x80;

    // These characters occur twice, and Windows uses the other place.
    private const int FirstExcludedPosition = 8_272;
    private const int LastExcludedPosition = 8_835;

    private static readonly Lazy<EncodingPositions> OwnPositions = new(() =>
    {
        return new EncodingPositions(EncodingIndex.Jis0208, position => position is < FirstExcludedPosition or > LastExcludedPosition);
    });

    protected override bool EncodeOther(Rune character, IBufferWriter<byte> output)
    {
        if (character.Value is FirstControlCharacter)
        {
            Append(output, FirstControlCharacter);
            return true;
        }

        if (IsRomanSign(character, out var value))
        {
            Append(output, value);
            return true;
        }

        if (IsHalfwidthKatakana(character))
        {
            Append(output, character.Value - FirstHalfwidthKatakana + 0xA1);
            return true;
        }

        if (!OwnPositions.Value.Find(ReplaceMinusSign(character), out var position))
        {
            return false;
        }

        var lead = position / CharactersPerLead;
        var leadOffset = lead < 0x1F
            ? 0x81
            : 0xC1;
        var trail = position % CharactersPerLead;
        var offset = trail < 0x3F
            ? 0x40
            : 0x41;
        Append(output, lead + leadOffset, trail + offset);
        return true;
    }
}
