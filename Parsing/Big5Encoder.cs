using System;
using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// Traditional Chinese. The additions for Hong Kong can be read, but the standard never produces
// them.
internal sealed class Big5Encoder : CharacterEncoder
{
    private const int CharactersPerLead = 157;
    private const int FirstPosition = (0xA1 - 0x81) * CharactersPerLead;

    private static readonly Lazy<EncodingPositions> Positions = new(() =>
    {
        return new EncodingPositions(EncodingIndex.Big5, position => position >= FirstPosition, "\u2550\u255E\u2561\u256A\u5341\u5345");
    });

    protected override bool EncodeOther(Rune character, IBufferWriter<byte> output)
    {
        if (!Positions.Value.Find(character, out var position))
        {
            return false;
        }

        var trail = position % CharactersPerLead;
        var offset = trail < 0x3F
            ? 0x40
            : 0x62;
        Append(output, (position / CharactersPerLead) + 0x81, trail + offset);
        return true;
    }
}
