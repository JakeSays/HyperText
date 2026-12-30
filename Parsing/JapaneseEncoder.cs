using System;
using System.Text;

namespace HyperText.Parsing;

// What the three Japanese encodings have in common.
internal abstract class JapaneseEncoder : CharacterEncoder
{
    protected const int YenSign = 0xA5;
    protected const int Overline = 0x203E;
    protected const int FirstHalfwidthKatakana = 0xFF61;
    protected const int LastHalfwidthKatakana = 0xFF9F;
    private const int MinusSign = 0x2212;
    private const int FullwidthHyphen = 0xFF0D;

    protected static Lazy<EncodingPositions> Positions { get; } = new(() => new EncodingPositions(EncodingIndex.Jis0208));

    // These two have the codes of a backslash and a tilde.
    protected static bool IsRomanSign(Rune character, out int value)
    {
        switch (character.Value)
        {
            case YenSign:
                value = '\\';
                return true;
            case Overline:
                value = '~';
                return true;
            default:
                value = 0;
                return false;
        }
    }

    protected static bool IsHalfwidthKatakana(Rune character)
    {
        return character.Value is >= FirstHalfwidthKatakana and <= LastHalfwidthKatakana;
    }

    // The table lacks the minus sign, but has a character that looks the same.
    protected static Rune ReplaceMinusSign(Rune character)
    {
        return character.Value is MinusSign
            ? new Rune(FullwidthHyphen)
            : character;
    }
}
