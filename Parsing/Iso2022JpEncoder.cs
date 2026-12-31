using System;
using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// Japanese in bytes below 0x80. Escape sequences select the character set for what follows.
internal sealed class Iso2022JpEncoder : JapaneseEncoder
{
    private const int CharactersPerLead = 94;
    private const int Escape = 0x1B;
    private const int ShiftOut = 0x0E;
    private const int ShiftIn = 0x0F;

    // The decoder knows the narrow letters, but mail programs did not support them. The wide ones
    // replace them here, in the order of the narrow ones.
    private const string FullwidthKatakana = "。「」、・ヲァィゥェォャュョッーアイウエオカキクケコサシスセソタチツテトナニヌネノハヒフヘホマミムメモヤユヨラリルレロワン゛゜";

    private CharacterSet _characterSet = CharacterSet.Ascii;

    private enum CharacterSet
    {
        Ascii,
        Roman,
        TwoBytes,
    }

    public override bool Encode(Rune character, IBufferWriter<byte> output)
    {
        // These control characters would change the meaning of the bytes that follow.
        if (character.Value is Escape or ShiftOut or ShiftIn)
        {
            LeaveTwoBytes(output);
            return false;
        }

        if (!character.IsAscii)
        {
            return EncodeOther(character, output);
        }

        var isRoman = _characterSet is CharacterSet.Roman && character.Value is not ('\\' or '~');
        if (!isRoman)
        {
            Select(CharacterSet.Ascii, output);
        }

        Append(output, character.Value);
        return true;
    }

    public override void Finish(IBufferWriter<byte> output)
    {
        Select(CharacterSet.Ascii, output);
    }

    protected override bool EncodeOther(Rune character, IBufferWriter<byte> output)
    {
        if (IsRomanSign(character, out var value))
        {
            Select(CharacterSet.Roman, output);
            Append(output, value);
            return true;
        }

        var replacement = IsHalfwidthKatakana(character)
            ? new Rune(FullwidthKatakana[character.Value - FirstHalfwidthKatakana])
            : ReplaceMinusSign(character);
        if (!Positions.Value.Find(replacement, out var position))
        {
            LeaveTwoBytes(output);
            return false;
        }

        Select(CharacterSet.TwoBytes, output);
        Append(output, (position / CharactersPerLead) + 0x21, (position % CharactersPerLead) + 0x21);
        return true;
    }

    // An ASCII text replaces a missing character. The other two character sets both contain
    // everything for this text.
    private void LeaveTwoBytes(IBufferWriter<byte> output)
    {
        if (_characterSet is CharacterSet.TwoBytes)
        {
            Select(CharacterSet.Ascii, output);
        }
    }

    private void Select(CharacterSet characterSet, IBufferWriter<byte> output)
    {
        if (_characterSet == characterSet)
        {
            return;
        }

        _characterSet = characterSet;
        switch (characterSet)
        {
            case CharacterSet.Ascii:
                Append(output, Escape, '(', 'B');
                break;
            case CharacterSet.Roman:
                Append(output, Escape, '(', 'J');
                break;
            case CharacterSet.TwoBytes:
                Append(output, Escape, '$', 'B');
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(characterSet), characterSet, "The character set is not defined.");
        }
    }
}
