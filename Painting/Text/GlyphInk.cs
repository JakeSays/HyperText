using System;
using SkiaSharp;
using Std.Html.Layout.Text;
using Std.Html.Painting.Fonts;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Text;

// Measures the visible parts of letters, which can be smaller or larger than their place in the line.
internal static class GlyphInk
{
    // The rectangle around all glyphs. The start of the text on the baseline is at zero.
    public static PaintRect FindBounds(ShapedText text)
    {
        const float PartsPerPixel = ShapedText.AdvancePartsPerPixel;
        var result = default(PaintRect);
        long advance = 0;
        foreach (var part in text.Parts)
        {
            var glyphs = part.Glyphs;
            var bounds = FindBounds(part);
            for (var i = 0; i < glyphs.Length; i++)
            {
                var offset = part.Run.Offsets?[part.Start + i] ?? default;
                if (!bounds[i].IsEmpty)
                {
                    var place = bounds[i];
                    place.Offset((advance / PartsPerPixel) + offset.X, offset.Y);
                    result = result.Unite(new PaintRect(place.Left, place.Top, place.Right, place.Bottom));
                }

                advance += glyphs[i].Advance;
            }
        }

        return result;
    }

    // Parts without a font do not have any visible glyphs.
    private static SKRect[] FindBounds(GlyphPart part)
    {
        var glyphs = part.Glyphs;
        var bounds = new SKRect[glyphs.Length];
        if (part.Run.Font is not SizedFont font)
        {
            return bounds;
        }

        var indices = new ushort[glyphs.Length];
        for (var i = 0; i < glyphs.Length; i++)
        {
            indices[i] = glyphs[i].Index;
        }

        font.SkiaFont.GetGlyphWidths(indices, Span<float>.Empty, bounds, null);
        return bounds;
    }
}
