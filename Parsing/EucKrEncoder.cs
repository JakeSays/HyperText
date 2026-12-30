using System;
using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// Korean.
internal sealed class EucKrEncoder : CharacterEncoder
{
    private const int CharactersPerLead = 190;

    private static readonly Lazy<EncodingPositions> Positions = new(() => new EncodingPositions(EncodingIndex.EucKr));

    protected override bool EncodeOther(Rune character, IBufferWriter<byte> output)
    {
        if (!Positions.Value.Find(character, out var position))
        {
            return false;
        }

        Append(output, (position / CharactersPerLead) + 0x81, (position % CharactersPerLead) + 0x41);
        return true;
    }
}
