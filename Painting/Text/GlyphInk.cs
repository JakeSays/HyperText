using System;
using SkiaSharp;
using Std.Html.Layout.Text;
using Std.Html.Painting.Display;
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
                    result = result.Unite(FindPlace(bounds[i], part.Run, advance / PartsPerPixel, offset));
                }

                advance += glyphs[i].Advance;
            }
        }

        return result;
    }

    // The result has the coordinates of the line.
    private static PaintRect FindPlace(SKRect bounds, GlyphRun run, float distance, GlyphOffset offset)
    {
        var place = run is { IsUpright: true, Metrics: { } metrics }
            ? UprightGlyphs.FindPlace(metrics, distance, offset)
            : new SKPoint(distance + offset.X, offset.Y);
        bounds.Offset(place);
        var rect = new PaintRect(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
        return run.IsUpright
            ? UprightGlyphs.TurnToLine(rect)
            : rect;
    }

    // Parts that lack a font do not have any visible glyphs.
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
