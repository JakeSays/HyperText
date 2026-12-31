using System;
using System.Diagnostics;

namespace HyperText.Parsing;

// Japanese in bytes below 0x80, a common encoding for mail. Escape sequences select the character
// set for what follows.
internal sealed class Iso2022JpDecoder
{
    private const byte Escape = 0x1B;
    private const int EscapeSequenceLength = 3;
    private const int CharactersPerLead = 94;
    private const char FirstHalfwidthKatakana = '\uFF61';

    private readonly CharacterBuffer _output = new();
    private CharacterSet _characterSet = CharacterSet.Ascii;

    // An escape sequence directly after another one is an error in the standard, because a sequence
    // that selects nothing could hide text from a filter.
    private bool _isDirectlyAfterEscape;

    private enum CharacterSet
    {
        Ascii,
        Roman,
        Katakana,
        TwoBytes,
    }

    public string Decode(ReadOnlySpan<byte> bytes)
    {
        var rest = bytes;
        while (!rest.IsEmpty)
        {
            var length = rest[0] is Escape
                ? ReadEscape(rest)
                : DecodeCharacter(rest);
            rest = rest[length..];
        }

        return _output.Text.ToString();
    }

    // Returns the number of bytes. For an invalid sequence, that is only the escape byte.
    private int ReadEscape(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < EscapeSequenceLength || !FindCharacterSet(bytes[1], bytes[2], out var characterSet))
        {
            _isDirectlyAfterEscape = false;
            AppendError();
            return 1;
        }

        if (_isDirectlyAfterEscape)
        {
            AppendError();
        }

        _characterSet = characterSet;
        _isDirectlyAfterEscape = true;
        return EscapeSequenceLength;
    }

    private static bool FindCharacterSet(byte second, byte third, out CharacterSet characterSet)
    {
        characterSet = CharacterSet.Ascii;
        if (second is (byte)'$' && third is (byte)'@' or (byte)'B')
        {
            characterSet = CharacterSet.TwoBytes;
            return true;
        }

        if (second is not (byte)'(')
        {
            return false;
        }

        switch (third)
        {
            case (byte)'B':
                return true;
            case (byte)'J':
                characterSet = CharacterSet.Roman;
                return true;
            case (byte)'I':
                characterSet = CharacterSet.Katakana;
                return true;
            default:
                return false;
        }
    }

    private int DecodeCharacter(ReadOnlySpan<byte> bytes)
    {
        _isDirectlyAfterEscape = false;
        var first = bytes[0];
        switch (_characterSet)
        {
            case CharacterSet.Ascii:
                AppendAscii(first);
                return 1;
            case CharacterSet.Roman:
                AppendRoman(first);
                return 1;
            case CharacterSet.Katakana:
                AppendKatakana(first);
                return 1;
            case CharacterSet.TwoBytes:
                return DecodePair(bytes);
            default:
                throw new UnreachableException();
        }
    }

    private void AppendAscii(byte value)
    {
        // The two control characters would select a character set in other variants of this
        // encoding.
        if (value is 0x0E or 0x0F or >= 0x80)
        {
            AppendError();
        }
        else
        {
            _output.Append((char)value);
        }
    }

    private void AppendRoman(byte value)
    {
        if (value is (byte)'\\')
        {
            _output.Append('\u00A5');
        }
        else if (value is (byte)'~')
        {
            _output.Append('\u203E');
        }
        else
        {
            AppendAscii(value);
        }
    }

    private void AppendKatakana(byte value)
    {
        if (value is >= 0x21 and <= 0x5F)
        {
            _output.Append((char)(FirstHalfwidthKatakana + value - 0x21));
        }
        else
        {
            AppendError();
        }
    }

    private int DecodePair(ReadOnlySpan<byte> bytes)
    {
        // An escape sequence counts even in the middle of a pair.
        if (!IsIndexByte(bytes[0]) || bytes.Length == 1 || bytes[1] is Escape)
        {
            AppendError();
            return 1;
        }

        var second = bytes[1];
        var position = (bytes[0] - 0x21) * CharactersPerLead + second - 0x21;
        if (IsIndexByte(second) && EncodingIndex.Jis0208.Find(position, out var character))
        {
            _output.Append(character);
        }
        else
        {
            AppendError();
        }

        return 2;
    }

    private static bool IsIndexByte(byte value)
    {
        return value is >= 0x21 and <= 0x7E;
    }

    private void AppendError()
    {
        _output.Append(HtmlTokenizer.ReplacementCharacter);
    }
}
