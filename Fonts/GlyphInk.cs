using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using SkiaSharp;

namespace HyperText.Fonts;

// Measures the visible parts of letters, which can be smaller or larger than their place in the
// line.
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
                if (!bounds[i].IsEmpty)
                {
                    result = result.Unite(FindPlace(bounds[i], part, i, advance / PartsPerPixel));
                }

                advance += glyphs[i].Advance;
            }
        }

        return result;
    }

    // The result has the coordinates of the line.
    private static PaintRect FindPlace(SKRect bounds, GlyphPart part, int index, float distance)
    {
        var place = part.FindPlace(index, distance);
        var rect = new PaintRect(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom).Move(place.X, place.Y);
        return part.Run.IsUpright
            ? UprightGlyphs.TurnToLine(rect)
            : rect;
    }

    // Parts that lack a font do not have any visible glyphs.
    private static SKRect[] FindBounds(GlyphPart part)
    {
        var glyphs = part.Glyphs;
        if (part.Run.Font is not SizedFont font)
        {
            return new SKRect[glyphs.Length];
        }

        var indices = new ushort[glyphs.Length];
        for (var i = 0; i < glyphs.Length; i++)
        {
            indices[i] = glyphs[i].Index;
        }

        return font.FindBoxes(indices);
    }
}
