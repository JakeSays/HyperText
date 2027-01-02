using System;
using System.Collections.Generic;
using System.Threading;
using HarfBuzzSharp;
using SkiaSharp;
using Buffer = HarfBuzzSharp.Buffer;

namespace HyperText.Fonts.Colors;

// The colorful glyphs of a font in the format "COLR", version 1. Skia leaves fonts to the system on
// Windows and macOS, where it cannot draw this format or only in new versions. HarfBuzz reads the
// glyphs there instead. Chrome uses a library of its own for these fonts as well.
internal sealed partial class ColorGlyphs
{
    // After this, the memory is released, and only the visible glyphs come back.
    private const int MaximumPictureCount = 100;
    private const long MaximumImageByteCount = 16 << 20;

    // The layout and the painter can use the font in different threads.
    private readonly Lock _lock = new();
    private readonly Dictionary<ushort, SKRect> _boxes = [];
    private readonly Dictionary<(ushort Glyph, SKColor TextColor), SKPicture> _pictures = [];
    private readonly Dictionary<(ushort Glyph, SKColor TextColor, SKMatrix Matrix), ColorGlyphImage> _images = [];
    private readonly Face _face;
    private readonly Font _font;
    private long _imageByteCount;

    // Whether Skia needs help with this format. On all other systems, it contains FreeType.
    public static bool AreNecessary => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();

    public ColorGlyphs(SKTypeface typeface)
    {
        _face = TableMemory.CreateFace(typeface);

        // The usual size of a font in HarfBuzz is that of its own units.
        _font = new Font(_face);
        _font.SetFunctionsOpenType();
    }

    ~ColorGlyphs()
    {
        _font.Dispose();
        _face.Dispose();
    }

    // Whether the glyph has colors. Skia can draw all others.
    public bool Contains(ushort glyph)
    {
        // HarfBuzz always finds colors for the picture of missing characters. If there are none,
        // the box is empty.
        const int MissingCharacter = 0;
        if (glyph == MissingCharacter && FindBox(glyph).IsEmpty)
        {
            return false;
        }

        var result = hb_ot_color_glyph_has_paint(_face.Handle, glyph) != 0
            || hb_ot_color_glyph_get_layers(_face.Handle, glyph, 0, 0, 0) > 0;
        GC.KeepAlive(this);
        return result;
    }

    // The colorful glyph that stands for the whole text, for example for an emoji that consists of
    // several characters. The result is null if there is none.
    public ushort? FindGlyph(string text)
    {
        using var buffer = new Buffer();
        buffer.Flags = BufferFlags.RemoveDefaultIgnorables;
        buffer.AddUtf16(text);
        buffer.GuessSegmentProperties();
        lock (_lock)
        {
            _font.Shape(buffer);
        }

        var glyphs = buffer.GlyphInfos;
        return glyphs.Length == 1 && Contains((ushort)glyphs[0].Codepoint)
            ? (ushort)glyphs[0].Codepoint
            : null;
    }

    // Converts the units of the font to the pixels of a square. The glyph is as wide as the square,
    // and its line is in the middle.
    public SKMatrix CreateSquareMatrix(ushort glyph, int size)
    {
        lock (_lock)
        {
            var width = _font.GetHorizontalGlyphAdvance(glyph);
            var unitWidth = width > 0
                ? width
                : _face.UnitsPerEm;
            var scale = size / (float)unitWidth;
            var middle = _font.TryGetHorizontalFontExtents(out var line)
                ? (line.Ascender + line.Descender) / 2f
                : 0;
            return new SKMatrix(scale, 0, 0, 0, -scale, (size / 2f) + (middle * scale), 0, 0, 1);
        }
    }

    // Converts the units of the font, whose vertical axis points upward, to the pixels of a font
    // with a size and a slant.
    public SKMatrix CreateMatrix(SKFont font)
    {
        var scale = font.Size / _face.UnitsPerEm;
        return new SKMatrix(scale * font.ScaleX, -scale * font.SkewX, 0, 0, -scale, 0, 0, 0, 1);
    }

    // The box around the visible part of a glyph, in the units of the font. It is empty if the
    // glyph is invisible.
    public SKRect FindBox(ushort glyph)
    {
        lock (_lock)
        {
            if (!_boxes.TryGetValue(glyph, out var box))
            {
                box = _font.TryGetGlyphExtents(glyph, out var extents)
                    ? new SKRect(extents.XBearing, extents.YBearing, extents.XBearing + extents.Width, extents.YBearing + extents.Height).Standardized
                    : SKRect.Empty;
                _boxes.Add(glyph, box);
            }

            return box;
        }
    }

    // Draws the shapes of a glyph. The canvas has the units of the font. The color is for the parts
    // that have the color of the text.
    public void DrawShapes(SKCanvas canvas, ushort glyph, SKColor textColor)
    {
        lock (_lock)
        {
            if (!_pictures.TryGetValue((glyph, textColor), out var picture))
            {
                if (_pictures.Count >= MaximumPictureCount)
                {
                    Clear(_pictures);
                }

                picture = ColorGlyphRecorder.Record(_font, glyph, FindBox(glyph), textColor);
                _pictures.Add((glyph, textColor), picture);
            }

            canvas.DrawPicture(picture);
        }

        GC.KeepAlive(this);
    }

    // Draws the pixels of a glyph, which is much faster if the same glyph appears again. The canvas
    // has the units of the font as well, but the start of the glyph has to be at a whole pixel. The
    // paint can change the pixels, for example because the text is partly transparent.
    public void DrawPixels(SKCanvas canvas, ushort glyph, SKColor textColor, SKPaint? paint)
    {
        var matrix = canvas.TotalMatrix;
        var place = SKPointI.Round(new SKPoint(matrix.TransX, matrix.TransY));
        matrix.TransX = 0;
        matrix.TransY = 0;
        canvas.Save();
        canvas.ResetMatrix();
        lock (_lock)
        {
            GetImage(glyph, textColor, matrix).Draw(canvas, place, paint);
        }

        canvas.Restore();
        GC.KeepAlive(this);
    }

    private static void Clear<TKey, TValue>(Dictionary<TKey, TValue> items)
        where TKey : notnull
        where TValue : IDisposable
    {
        foreach (var item in items.Values)
        {
            item.Dispose();
        }

        items.Clear();
    }

    private ColorGlyphImage GetImage(ushort glyph, SKColor textColor, SKMatrix matrix)
    {
        var key = (glyph, textColor, matrix);
        if (_images.TryGetValue(key, out var image))
        {
            return image;
        }

        if (_imageByteCount > MaximumImageByteCount)
        {
            Clear(_images);
            _imageByteCount = 0;
        }

        var box = FindBox(glyph);
        using var picture = ColorGlyphRecorder.Record(_font, glyph, box, textColor);
        image = new ColorGlyphImage(picture, box, matrix);
        _images.Add(key, image);
        _imageByteCount += image.ByteCount;
        return image;
    }
}
