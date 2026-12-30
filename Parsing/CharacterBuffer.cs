using System;
using System.Text;

namespace HyperText.Parsing;

// Collects characters. Clearing the buffer keeps its memory for the next token.
internal sealed class CharacterBuffer
{
    private const int InitialCapacity = 128;

    private char[] _characters = [];

    public int Length { get; private set; }

    public ReadOnlySpan<char> Text => _characters.AsSpan(0, Length);

    public void Append(char character)
    {
        if (Length == _characters.Length)
        {
            Grow(1);
        }

        _characters[Length] = character;
        Length++;
    }

    public void Append(ReadOnlySpan<char> text)
    {
        var target = Reserve(text.Length);
        text.CopyTo(target);
    }

    public void Append(Rune character)
    {
        var target = Reserve(character.Utf16SequenceLength);
        character.EncodeToUtf16(target);
    }

    public void AppendAscii(ReadOnlySpan<byte> bytes)
    {
        // Latin-1 has the same characters for these bytes, and .NET converts it fast.
        var target = Reserve(bytes.Length);
        Encoding.Latin1.GetChars(bytes, target);
    }

    // HTML only ignores the case of ASCII letters, so all others stay as they are.
    public void AppendLowercase(ReadOnlySpan<char> text)
    {
        var target = Reserve(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            target[i] = GetLowercase(text[i]);
        }
    }

    public void AppendLowercase(char character)
    {
        var lowercase = GetLowercase(character);
        Append(lowercase);
    }

    public void Clear()
    {
        Length = 0;
    }

    private static char GetLowercase(char character)
    {
        return char.IsAsciiLetterUpper(character)
            ? char.ToLowerInvariant(character)
            : character;
    }

    private Span<char> Reserve(int count)
    {
        if (count > _characters.Length - Length)
        {
            Grow(count);
        }

        var target = _characters.AsSpan(Length, count);
        Length += count;
        return target;
    }

    private void Grow(int additionalCount)
    {
        var doubled = Math.Min(2L * _characters.Length, Array.MaxLength);
        var capacity = Math.Max(checked(Length + additionalCount), (int)doubled);
        Array.Resize(ref _characters, Math.Max(capacity, InitialCapacity));
    }
}
