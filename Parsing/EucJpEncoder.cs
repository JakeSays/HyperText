using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// Japanese, in the variant of Unix. The second table can be read, but the standard never produces
// it.
internal sealed class EucJpEncoder : JapaneseEncoder
{
    private const int CharactersPerLead = 94;
    private const int KatakanaPrefix = 0x8E;

    protected override bool EncodeOther(Rune character, IBufferWriter<byte> output)
    {
        if (IsRomanSign(character, out var value))
        {
            Append(output, value);
            return true;
        }

        if (IsHalfwidthKatakana(character))
        {
            Append(output, KatakanaPrefix, character.Value - FirstHalfwidthKatakana + 0xA1);
            return true;
        }

        if (!Positions.Value.Find(ReplaceMinusSign(character), out var position))
        {
            return false;
        }

        Append(output, (position / CharactersPerLead) + 0xA1, (position % CharactersPerLead) + 0xA1);
        return true;
    }
}
