using System;

namespace HyperText.Parsing;

// Japanese, in the variant of Unix.
internal sealed class EucJpDecoder : MultiByteDecoder
{
    private const int CharactersPerLead = 94;
    private const byte KatakanaPrefix = 0x8E;
    private const byte SupplementaryPrefix = 0x8F;
    private const char FirstHalfwidthKatakana = '\uFF61';

    protected override int DecodeCharacter(ReadOnlySpan<byte> bytes, CharacterBuffer output)
    {
        var first = bytes[0];
        if (first is not (KatakanaPrefix or SupplementaryPrefix or >= 0xA1 and <= 0xFE) || bytes.Length == 1)
        {
            return AppendInvalidByte(output);
        }

        var second = bytes[1];
        if (first is KatakanaPrefix && second is >= 0xA1 and <= 0xDF)
        {
            output.Append((char)(FirstHalfwidthKatakana + second - 0xA1));
            return 2;
        }

        if (!IsIndexByte(second) || first is KatakanaPrefix)
        {
            return AppendInvalidPair(second, output);
        }

        return first is SupplementaryPrefix
            ? DecodeSupplementaryCharacter(bytes, output)
            : AppendPair(EncodingIndex.Jis0208, GetPosition(first, second), second, output);
    }

    // The prefix is followed by a pair for the second table.
    private static int DecodeSupplementaryCharacter(ReadOnlySpan<byte> bytes, CharacterBuffer output)
    {
        if (bytes.Length == 2)
        {
            output.Append(HtmlTokenizer.ReplacementCharacter);
            return 2;
        }

        var third = bytes[2];
        if (!IsIndexByte(third))
        {
            return 1 + AppendInvalidPair(third, output);
        }

        return 1 + AppendPair(EncodingIndex.Jis0212, GetPosition(bytes[1], third), third, output);
    }

    private static bool IsIndexByte(byte value)
    {
        return value is >= 0xA1 and <= 0xFE;
    }

    private static int GetPosition(byte lead, byte trail)
    {
        return (lead - 0xA1) * CharactersPerLead + trail - 0xA1;
    }
}
