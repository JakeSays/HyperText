using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Layout.Text;

namespace HyperText.Fonts.Glyphs;

// The characters of neighboring glyphs, as a PDF file needs them. A reader of the file can then
// copy the text and search in it, even if a glyph stands for several letters.
internal sealed class GlyphCharacters
{
    // The characters in UTF-8
    public byte[] Bytes { get; }

    // For each glyph, the index of its first byte
    public uint[] Starts { get; }

    private GlyphCharacters(byte[] bytes, uint[] starts)
    {
        Bytes = bytes;
        Starts = starts;
    }

    // The part has at least one glyph. The result is null if its text is not known, which is always
    // the case on the screen.
    public static GlyphCharacters? Create(ShapedText shape, GlyphPart part)
    {
        if (part.Run.Text is not { } text)
        {
            return null;
        }

        var glyphs = part.Glyphs;
        var starts = new HashSet<int>();
        var first = int.MaxValue;
        var last = 0;
        foreach (var glyph in glyphs)
        {
            starts.Add(glyph.Character);
            first = int.Min(first, glyph.Character);
            last = int.Max(last, glyph.Character);
        }

        var end = FindEnd(shape, part, last);
        var bytes = new byte[Encoding.UTF8.GetMaxByteCount(end - first)];
        var places = new int[end - first];
        var length = 0;
        var i = first;
        while (i < end)
        {
            places[i - first] = length;
            Rune.DecodeFromUtf16(text.AsSpan(i, end - i), out var rune, out var count);

            // Every glyph needs at least one character. All others of this kind would only be in
            // the way in a copied text.
            if (starts.Contains(i) || !IsInvisible(rune))
            {
                length += rune.EncodeToUtf8(bytes.AsSpan(length));
            }

            i += count;
        }

        var glyphStarts = new uint[glyphs.Length];
        for (var k = 0; k < glyphs.Length; k++)
        {
            glyphStarts[k] = (uint)places[glyphs[k].Character - first];
        }

        return new GlyphCharacters(bytes[..length], glyphStarts);
    }

    // The same characters for some of the glyphs. The characters of a missing glyph then belong to
    // the one before it.
    public GlyphCharacters Select(int[] glyphs)
    {
        return new GlyphCharacters(Bytes, Array.ConvertAll(glyphs, i => Starts[i]));
    }

    // The end of the characters after the last one that has a glyph, in the text of the run
    private static int FindEnd(ShapedText shape, GlyphPart part, int last)
    {
        var distance = part.GetCharacter(0) - part.Glyphs[0].Character;
        var end = shape.End;
        foreach (var other in shape.Parts)
        {
            if (other.Count == 0)
            {
                continue;
            }

            var start = int.Min(other.GetCharacter(0), other.GetCharacter(other.Count - 1));
            if (start > last + distance)
            {
                end = int.Min(end, start);
            }
        }

        return int.Clamp(end - distance, last + 1, part.Run.Text!.Length);
    }

    // Soft hyphens, and the characters that only change the direction of the text
    private static bool IsInvisible(Rune rune)
    {
        return rune.Value is 0xAD or 0x200B or (>= 0x202A and <= 0x202E) or (>= 0x2066 and <= 0x2069);
    }
}
