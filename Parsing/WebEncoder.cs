using System;
using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// Encodes a text that arrives in several parts, for .NET's class Encoder.
internal sealed class WebEncoder : Encoder
{
    private readonly CharacterEncoding _encoding;

    private CharacterEncoder _encoder;

    // The first half of a character whose second half has not arrived yet, or zero.
    private char _highSurrogate;

    public WebEncoder(CharacterEncoding encoding, EncoderFallback fallback)
    {
        _encoding = encoding;
        _encoder = CharacterEncoder.Create(encoding);
        Fallback = fallback;
    }

    public override int GetByteCount(char[] chars, int index, int count, bool flush)
    {
        // Counting must not change the state of this object.
        var copy = new WebEncoder(_encoding, Fallback!)
        {
            _encoder = _encoder.Copy(),
            _highSurrogate = _highSurrogate,
        };
        return copy.Encode(chars.AsSpan(index, count), flush).Length;
    }

    public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex, bool flush)
    {
        return GetBytes(chars.AsSpan(charIndex, charCount), bytes.AsSpan(byteIndex), flush);
    }

    public override int GetBytes(ReadOnlySpan<char> chars, Span<byte> bytes, bool flush)
    {
        var result = Encode(chars, flush);
        result.CopyTo(bytes);
        return result.Length;
    }

    public override void Reset()
    {
        _encoder = CharacterEncoder.Create(_encoding);
        _highSurrogate = '\0';
        FallbackBuffer.Reset();
    }

    public byte[] Encode(ReadOnlySpan<char> text, bool isLast)
    {
        var output = new ArrayBufferWriter<byte>(text.Length + 1);
        for (var i = 0; i < text.Length; i++)
        {
            var unit = text[i];
            if (_highSurrogate is not '\0')
            {
                var isPair = Rune.TryCreate(_highSurrogate, unit, out var pair);
                var first = isPair
                    ? pair
                    : Rune.ReplacementChar;
                _highSurrogate = '\0';
                Encode(first, i, output);
                if (isPair)
                {
                    continue;
                }
            }

            if (char.IsHighSurrogate(unit))
            {
                _highSurrogate = unit;
                continue;
            }

            var character = Rune.TryCreate(unit, out var valid)
                ? valid
                : Rune.ReplacementChar;
            Encode(character, i, output);
        }

        if (isLast)
        {
            Finish(text.Length, output);
        }

        return output.WrittenSpan.ToArray();
    }

    private void Finish(int position, ArrayBufferWriter<byte> output)
    {
        if (_highSurrogate is not '\0')
        {
            _highSurrogate = '\0';
            Encode(Rune.ReplacementChar, position, output);
        }

        _encoder.Finish(output);
    }

    private void Encode(Rune character, int position, ArrayBufferWriter<byte> output)
    {
        if (_encoder.Encode(character, output))
        {
            return;
        }

        // The only ASCII characters that can be missing would change the meaning of the text after
        // them. The standard reports them as unknown characters.
        var missingCharacter = character.IsAscii
            ? Rune.ReplacementChar
            : character;
        Span<char> units = stackalloc char[2];
        var hasReplacement = missingCharacter.EncodeToUtf16(units) == 1
            ? FallbackBuffer.Fallback(units[0], position)
            : FallbackBuffer.Fallback(units[0], units[1], position);
        while (hasReplacement && FallbackBuffer.GetNextChar() is not '\0' and var replacement)
        {
            // A replacement that is missing itself must not lead to another one.
            if (Rune.TryCreate(replacement, out var unit))
            {
                _encoder.Encode(unit, output);
            }
        }
    }
}
