using System;
using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// Simplified Chinese. GBK is the older part, which only has sequences of one or two bytes.
internal sealed class Gb18030Encoder : CharacterEncoder
{
    private const int CharactersPerLead = 190;
    private const int EuroSign = 0x20AC;
    private const int EuroByte = 0x80;

    // The standard leaves this one out, because the decoder produces another character for its
    // bytes.
    private const int ExcludedCharacter = 0xE5E5;

    private static readonly Lazy<EncodingPositions> Positions = new(() => new EncodingPositions(EncodingIndex.Gb18030));

    private readonly bool _isGbk;

    public Gb18030Encoder(bool isGbk)
    {
        _isGbk = isGbk;
    }

    protected override bool EncodeOther(Rune character, IBufferWriter<byte> output)
    {
        if (character.Value is ExcludedCharacter)
        {
            return false;
        }

        if (_isGbk && character.Value is EuroSign)
        {
            Append(output, EuroByte);
            return true;
        }

        if (FindFormerPair(character) is { } pair)
        {
            Append(output, pair >> 8, pair & 0xFF);
            return true;
        }

        if (Positions.Value.Find(character, out var position))
        {
            var trail = position % CharactersPerLead;
            var offset = trail < 0x3F
                ? 0x40
                : 0x41;
            Append(output, (position / CharactersPerLead) + 0x81, trail + offset);
            return true;
        }

        if (_isGbk)
        {
            return false;
        }

        AppendLongSequence(output, Gb18030Ranges.FindPosition(character));
        return true;
    }

    // Older versions of the encoding used private characters for these pairs. Text with them has to
    // stay the same.
    private static int? FindFormerPair(Rune character)
    {
        return character.Value switch
        {
            0xE78D => 0xA6D9,
            0xE78E => 0xA6DA,
            0xE78F => 0xA6DB,
            0xE790 => 0xA6DC,
            0xE791 => 0xA6DD,
            0xE792 => 0xA6DE,
            0xE793 => 0xA6DF,
            0xE794 => 0xA6EC,
            0xE795 => 0xA6ED,
            0xE796 => 0xA6F3,
            0xE81E => 0xFE59,
            0xE826 => 0xFE61,
            0xE82B => 0xFE66,
            0xE82C => 0xFE67,
            0xE832 => 0xFE6D,
            0xE843 => 0xFE7E,
            0xE854 => 0xFE90,
            0xE864 => 0xFEA0,
            _ => null,
        };
    }

    private static void AppendLongSequence(IBufferWriter<byte> output, int position)
    {
        var fourth = position % 10;
        var third = position / 10 % 126;
        var second = position / (10 * 126) % 10;
        var first = position / (10 * 126 * 10);
        Append(output, first + 0x81, second + 0x30, third + 0x81, fourth + 0x30);
    }
}
