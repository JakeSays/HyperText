using System.Collections.Immutable;
using System.Numerics;
using SkiaSharp;
using Std.Html.Layout.Text;
using Std.Html.Painting.Fonts;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Display;

// The glyphs of a text in one font, with their places. The painter uses it several times if the text has shadows.
internal sealed class GlyphBlock
{
    public SKTextBlob Blob { get; }

    // The area of the glyphs around the start of the text on the baseline
    public PaintRect Bounds { get; }

    // Whether these are Chinese, Japanese or Korean characters. A line below them does not leave gaps.
    public bool IsIdeographic { get; }

    private GlyphBlock(SKTextBlob blob, PaintRect bounds, bool isIdeographic)
    {
        Blob = blob;
        Bounds = bounds;
        IsIdeographic = isIdeographic;
    }

    // The blocks of a text, one for each font. The text keeps them, because an editor draws most texts again after each key press.
    public static ImmutableArray<GlyphBlock> GetBlocks(ShapedText text)
    {
        if (text.Drawing is not ImmutableArray<GlyphBlock> blocks)
        {
            blocks = Create(text);
            text.Drawing = blocks;
        }

        return blocks;
    }

    // Parts that lack a font are empty areas.
    private static ImmutableArray<GlyphBlock> Create(ShapedText text)
    {
        const float PartsPerPixel = ShapedText.AdvancePartsPerPixel;
        var blocks = ImmutableArray.CreateBuilder<GlyphBlock>(text.Parts.Length);
        long advance = 0;
        foreach (var part in text.Parts)
        {
            var glyphs = part.Glyphs;
            if (part.Run.Font is not SizedFont font)
            {
                foreach (var glyph in glyphs)
                {
                    advance += glyph.Advance;
                }

                continue;
            }

            var indices = new ushort[glyphs.Length];
            var places = new SKPoint[glyphs.Length];
            var start = advance;
            for (var i = 0; i < glyphs.Length; i++)
            {
                var offset = part.Run.Offsets?[part.Start + i] ?? default;
                indices[i] = glyphs[i].Index;
                places[i] = new SKPoint((advance / PartsPerPixel) + offset.X, offset.Y);
                advance += glyphs[i].Advance;
            }

            using var builder = new SKTextBlobBuilder();
            builder.AddPositionedRun(indices, font.SkiaFont, places);
            if (builder.Build() is { } blob)
            {
                var bounds = FindBounds(font, places, start / PartsPerPixel, advance / PartsPerPixel);
                blocks.Add(new GlyphBlock(blob, bounds, part.Run.IsIdeographic));
            }
        }

        return blocks.DrainToImmutable();
    }

    // Finds the places where a line below the text would cross letters. The result has pairs of a start and an end.
    public ImmutableArray<Vector2> FindIntersections(float top, float bottom)
    {
        var numbers = Blob.GetIntercepts(top, bottom);
        var places = ImmutableArray.CreateBuilder<Vector2>(numbers.Length / 2);
        for (var i = 0; i + 1 < numbers.Length; i += 2)
        {
            places.Add(new Vector2(numbers[i], numbers[i + 1]));
        }

        return places.DrainToImmutable();
    }

    // The largest box of all glyphs in the font around each place. The exact box would take too long to find.
    private static PaintRect FindBounds(SizedFont font, SKPoint[] places, float start, float end)
    {
        var top = 0f;
        var bottom = 0f;
        foreach (var place in places)
        {
            top = float.Min(top, place.Y);
            bottom = float.Max(bottom, place.Y);
            start = float.Min(start, place.X);
            end = float.Max(end, place.X);
        }

        // Some fonts do not tell the box, or it is wrong, so at least the size of the font is added on each side.
        var metrics = font.SkiaFont.Metrics;
        var size = font.Size;
        return new PaintRect(
            start + float.Min(metrics.XMin, -size),
            top + float.Min(metrics.Top, -2 * size),
            end + float.Max(metrics.XMax, size),
            bottom + float.Max(metrics.Bottom, size));
    }
}
