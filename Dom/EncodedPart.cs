using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Dom;

// A part of a text in an old encoding, or a character that the encoding lacks.
internal sealed class EncodedPart
{
    // Enough for a character in any encoding, with an escape sequence in front of it.
    private const int MaximumBytesPerCharacter = 16;

    // One encoding uses these to switch between its character sets, so they are never a part of a
    // text there.
    private static readonly SearchValues<char> SwitchingCharacters = SearchValues.Create("\u000E\u000F\u001B");

    public byte[] Bytes { get; }

    public Rune? MissingCharacter { get; }

    private EncodedPart(byte[] bytes, Rune? missingCharacter)
    {
        Bytes = bytes;
        MissingCharacter = missingCharacter;
    }

    public static List<EncodedPart> Split(string text, Encoding encoding)
    {
        var parts = new List<EncodedPart>();
        var isSimple = Ascii.IsValid(text) && !text.AsSpan().ContainsAny(SwitchingCharacters);
        if (isSimple || encoding is UTF8Encoding or UnicodeEncoding)
        {
            // Forms and URIs never use an encoding with two bytes for each letter.
            parts.Add(new EncodedPart(Encoding.UTF8.GetBytes(text), null));
            return parts;
        }

        // One object encodes the whole text, because the bytes can depend on the characters before.
        var fallback = new MissingCharacterFallback();
        var encoder = encoding.GetEncoder();
        encoder.Fallback = fallback;
        var output = new ArrayBufferWriter<byte>();
        var units = new char[2];
        foreach (var character in text.EnumerateRunes())
        {
            var count = character.EncodeToUtf16(units);
            output.Advance(encoder.GetBytes(units.AsSpan(0, count), output.GetSpan(MaximumBytesPerCharacter), false));
            if (fallback.RemoveMissingCharacter() is { } missingCharacter)
            {
                AddBytes(parts, output);
                parts.Add(new EncodedPart([], missingCharacter));
            }
        }

        output.Advance(encoder.GetBytes([], output.GetSpan(MaximumBytesPerCharacter), true));
        AddBytes(parts, output);
        return parts;
    }

    private static void AddBytes(List<EncodedPart> parts, ArrayBufferWriter<byte> output)
    {
        if (output.WrittenCount > 0)
        {
            parts.Add(new EncodedPart(output.WrittenSpan.ToArray(), null));
            output.Clear();
        }
    }
}
