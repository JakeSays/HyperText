using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using HyperText.Layout.Text;
using HyperText.Painting.Fonts;
using HyperText.Painting.Geometry;
using SkiaSharp;

namespace HyperText.Painting.Display;

// The glyphs of a text in one font, with their places. The painter uses it several times if the text has shadows.
internal sealed class GlyphBlock
{
    // The places are relative to the start of the text on the baseline. For upright glyphs in a vertical line, they are those on the screen,
    // while everything else belongs to the line before it is turned.
    private readonly SKPoint[] _places;

    // The places of the glyphs that Skia draws itself
    private readonly SKPoint[] _plainPlaces;

    // The characters of the glyphs, or null on the screen
    private readonly GlyphCharacters? _characters;
    private readonly float _widthScale;

    public SizedFont Font { get; }

    public ushort[] Glyphs { get; }

    // The glyphs that Skia draws itself, which are nearly always all of them
    public ushort[] PlainGlyphs { get; }

    // The plain glyphs for Skia, or null if there are none.
    public SKTextBlob? Blob { get; }

    // All other glyphs, or null if there are none.
    public ColorGlyphRun? ColorGlyphs { get; }

    // The area of the glyphs around the start of the text on the baseline
    public PaintRect Bounds { get; }

    // Whether these are Chinese, Japanese or Korean characters. A line below them does not leave gaps.
    public bool IsIdeographic { get; }

    // How the glyphs stand in a vertical line.
    public GlyphPose Pose { get; }

    private GlyphBlock(GlyphRun run, SizedFont font, ushort[] glyphs, SKPoint[] places, GlyphCharacters? characters, float start, float end)
        : this(font, run.Pose, glyphs, places, characters, start, end, run.WidthScale)
    {
        IsIdeographic = run.IsIdeographic;
    }

    // The start and the end are distances on the baseline.
    private GlyphBlock(
        SizedFont font,
        GlyphPose pose,
        ushort[] glyphs,
        SKPoint[] places,
        GlyphCharacters? characters,
        float start,
        float end,
        float widthScale = 1)
    {
        Font = font;
        Glyphs = glyphs;
        PlainGlyphs = glyphs;
        _places = places;
        _plainPlaces = places;
        _characters = characters;
        Pose = pose;
        _widthScale = widthScale;
        if (font.Face.ColorGlyphs is { } colors && Array.Exists(glyphs, colors.Contains))
        {
            var colorful = FindIndices(glyphs, colors.Contains);
            var plain = FindIndices(glyphs, glyph => !colors.Contains(glyph));
            using var narrowFont = CreateNarrowFont(font.SkiaFont);
            ColorGlyphs = new ColorGlyphRun(
                colors,
                narrowFont ?? font.SkiaFont,
                Array.ConvertAll(colorful, i => glyphs[i]),
                Array.ConvertAll(colorful, i => places[i]));
            PlainGlyphs = Array.ConvertAll(plain, i => glyphs[i]);
            _plainPlaces = Array.ConvertAll(plain, i => places[i]);
            _characters = characters?.Select(plain);
        }

        Blob = CreateBlob(font.SkiaFont);
        var isUpright = pose is GlyphPose.Upright or GlyphPose.UprightSlanted;
        var line = isUpright
            ? new PaintRect(0, start, 0, end)
            : new PaintRect(start, 0, end, 0);
        var bounds = characters is null
            ? FindLargestBounds(line)
            : FindExactBounds(line);
        if (Pose is GlyphPose.UprightSlanted or GlyphPose.TurnedSlanted)
        {
            bounds = bounds.Expand(font.Size);
        }

        Bounds = isUpright
            ? UprightGlyphs.TurnToLine(bounds)
            : bounds;
    }

    // Emphasis marks, whose middle is at the given distances from the start of the text. The origin of the block is on the baseline of the marks.
    public static GlyphBlock CreateMarks(EmphasisMark mark, SizedFont font, List<float> middles, float letterSpacing)
    {
        // As in Chrome, marks that are not upright lack the slant of an oblique font in vertical lines.
        var isUpright = mark.Pose is GlyphPose.Upright or GlyphPose.UprightSlanted;
        var pose = isUpright
            ? mark.Pose
            : GlyphPose.Turned;
        var center = font.FindCenter(mark.Glyph);
        var glyphs = new ushort[middles.Count];
        var places = new SKPoint[middles.Count];
        for (var i = 0; i < glyphs.Length; i++)
        {
            glyphs[i] = mark.Glyph;
            places[i] = isUpright
                ? UprightGlyphs.FindPlace(font.Metrics, middles[i], new GlyphOffset(-center.X, -center.Y))
                : new SKPoint(middles[i] - center.X - (letterSpacing / 2), 0);
        }

        return new GlyphBlock(font, pose, glyphs, places, null, middles[0], middles[^1]);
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

            if (glyphs.IsEmpty)
            {
                continue;
            }

            var numbers = new ushort[glyphs.Length];
            var places = new SKPoint[glyphs.Length];
            var start = advance / PartsPerPixel;
            for (var i = 0; i < glyphs.Length; i++)
            {
                var offset = part.Run.Offsets?[part.Start + i] ?? default;
                numbers[i] = glyphs[i].Index;
                places[i] = part.Run.IsUpright
                    ? UprightGlyphs.FindPlace(font.Metrics, advance / PartsPerPixel, offset)
                    : new SKPoint((advance / PartsPerPixel) + offset.X, offset.Y);
                advance += glyphs[i].Advance;
            }

            var characters = GlyphCharacters.Create(text, part);
            blocks.Add(new GlyphBlock(part.Run, font, numbers, places, characters, start, advance / PartsPerPixel));
        }

        return blocks.DrainToImmutable();
    }

    // The same glyphs with another font for Skia, which has to use the same numbers for them. A PDF file has its own version of each font.
    public SKTextBlob? CreateBlob(SKFont font)
    {
        if (PlainGlyphs.Length == 0)
        {
            return null;
        }

        using var narrowFont = CreateNarrowFont(font);
        using var builder = new SKTextBlobBuilder();
        if (_characters is null)
        {
            builder.AddPositionedRun(PlainGlyphs, narrowFont ?? font, _plainPlaces);
            return builder.Build();
        }

        var run = builder.AllocatePositionedTextRun(narrowFont ?? font, PlainGlyphs.Length, _characters.Bytes.Length);
        PlainGlyphs.CopyTo(run.Glyphs);
        _plainPlaces.CopyTo(run.Positions);
        _characters.Bytes.CopyTo(run.Text);
        _characters.Starts.CopyTo(run.Clusters);
        return builder.Build();
    }

    // Finds the places where a line below the text would cross letters. The result has pairs of a start and an end.
    public ImmutableArray<Vector2> FindIntersections(float top, float bottom)
    {
        var numbers = Blob?.GetIntercepts(top, bottom) ?? [];
        var places = ImmutableArray.CreateBuilder<Vector2>(numbers.Length / 2);
        for (var i = 0; i + 1 < numbers.Length; i += 2)
        {
            places.Add(new Vector2(numbers[i], numbers[i + 1]));
        }

        return places.DrainToImmutable();
    }

    private static int[] FindIndices(ushort[] glyphs, Predicate<ushort> condition)
    {
        return [.. Enumerable.Range(0, glyphs.Length).Where(i => condition(glyphs[i]))];
    }

    // The same font with narrower letters, or null if they have their usual width.
    private SKFont? CreateNarrowFont(SKFont font)
    {
        if (_widthScale == 1)
        {
            return null;
        }

        var result = Font.CreateSkiaFont(font.Typeface);
        result.ScaleX = _widthScale;
        return result;
    }

    // The box around the glyphs. A printed page only contains the text if this box is on it.
    private PaintRect FindExactBounds(PaintRect line)
    {
        var boxes = Font.FindBoxes(Glyphs);

        // Spaces do not have a box, but they are a part of the text as well.
        const float LineHeight = 1;
        var bounds = line.Width > 0
            ? new PaintRect(line.Left, line.Top - LineHeight, line.Right, line.Bottom)
            : new PaintRect(line.Left, line.Top, line.Right + LineHeight, line.Bottom);
        for (var i = 0; i < boxes.Length; i++)
        {
            var box = boxes[i];
            bounds = bounds.Unite(new PaintRect(box.Left, box.Top, box.Right, box.Bottom).Move(_places[i].X, _places[i].Y));
        }

        return bounds;
    }

    // The largest box of all glyphs in the font around each place. Finding the exact box would need too much time.
    private PaintRect FindLargestBounds(PaintRect line)
    {
        var bounds = line;
        foreach (var place in _places)
        {
            bounds = new PaintRect(
                float.Min(bounds.Left, place.X),
                float.Min(bounds.Top, place.Y),
                float.Max(bounds.Right, place.X),
                float.Max(bounds.Bottom, place.Y));
        }

        // Some fonts do not tell the box, or it is wrong, so at least the size of the font is added on each side.
        var metrics = Font.SkiaFont.Metrics;
        var size = Font.Size;
        return new PaintRect(
            bounds.Left + float.Min(metrics.XMin, -size),
            bounds.Top + float.Min(metrics.Top, -2 * size),
            bounds.Right + float.Max(metrics.XMax, size),
            bounds.Bottom + float.Max(metrics.Bottom, size));
    }
}
