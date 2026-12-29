using System;
using System.Collections.Generic;
using SkiaSharp;

namespace Std.Html.Painting.Fonts;

// The widths of the glyphs in a font with a certain size, as Skia draws them
internal sealed class GlyphSizes
{
    private const int PartsPerPixel = 1 << 16;

    private readonly SKFont _font;

    // The size of the pictures in a font for emoji, or null for all other fonts
    private readonly int? _pictureSize;
    private readonly Dictionary<uint, int> _advances = [];
    private readonly FontFace _face;
    private VerticalGlyphSizes? _vertical;

    // The sizes for vertical lines. Most documents do not need them.
    public VerticalGlyphSizes Vertical => _vertical ??= new VerticalGlyphSizes(_face.VerticalData, _font);

    public GlyphSizes(FontFace face, SKFont font)
    {
        _face = face;
        _font = font;
        _pictureSize = FontFile.FindPictureSize(font.Typeface, font.Size);
    }

    // The distance to the next glyph, in 65,536ths of a pixel
    public int GetAdvance(uint glyph)
    {
        if (_advances.TryGetValue(glyph, out var advance))
        {
            return advance;
        }

        var glyphs = (ReadOnlySpan<ushort>)[(ushort)glyph];
        var widths = (Span<float>)[0];
        if (_pictureSize is { } pictureSize)
        {
            // Skia rounds the sizes of smaller pictures too early.
            using var font = new SKFont(_font.Typeface, pictureSize);
            font.GetGlyphWidths(glyphs, widths, [], null);
            widths[0] *= _font.Size / pictureSize;
        }
        else
        {
            _font.GetGlyphWidths(glyphs, widths, [], null);
        }

        advance = (int)(widths[0] * PartsPerPixel);
        _advances.Add(glyph, advance);
        return advance;
    }
}
