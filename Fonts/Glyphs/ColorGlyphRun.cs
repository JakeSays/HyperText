using System;
using System.Numerics;
using HyperText.Fonts.Colors;
using SkiaSharp;

namespace HyperText.Fonts.Glyphs;

// The colorful glyphs of a text that Skia cannot draw itself, with their places
internal sealed class ColorGlyphRun
{
    private readonly ColorGlyphs _colors;

    // Converts the units of the font to pixels.
    private readonly SKMatrix _matrix;
    private readonly ushort[] _glyphs;

    // Relative to the start of the text on the baseline
    private readonly SKPoint[] _places;

    public ColorGlyphRun(ColorGlyphs colors, SKFont font, ushort[] glyphs, SKPoint[] places)
    {
        _colors = colors;
        _matrix = colors.CreateMatrix(font);
        _glyphs = glyphs;
        _places = places;
    }

    // Draws all glyphs into something that Skia can still enlarge, for example a PDF file. The
    // color is for the parts that have the color of the text. If there is a layer, each glyph is
    // drawn into a layer with this paint, for example because the text is partly transparent.
    public void DrawShapes(SKCanvas canvas, Vector2 origin, SKColor textColor, SKPaint? layer)
    {
        for (var i = 0; i < _glyphs.Length; i++)
        {
            DrawShapes(canvas, _glyphs[i], FindPlace(i, origin), textColor, layer);
        }
    }

    // Draws all glyphs into something that consists of pixels, such as the screen. As in Chrome, a
    // glyph that is not very large starts at a whole pixel.
    public void DrawPixels(SKCanvas canvas, Vector2 origin, SKColor textColor, SKPaint? layer)
    {
        for (var i = 0; i < _glyphs.Length; i++)
        {
            var place = FindPlace(i, origin);
            canvas.Save();
            if (!MoveToWholePixel(canvas, place, FindBox(_glyphs[i], place)) || layer is { ImageFilter: not null })
            {
                DrawShapes(canvas, _glyphs[i], place, textColor, layer);
            }
            else
            {
                canvas.Translate(place);
                canvas.Concat(_matrix);
                _colors.DrawPixels(canvas, _glyphs[i], textColor, layer);
            }

            canvas.Restore();
        }
    }

    // Skia rounds the place down after it has added a part of a pixel. The result is false if the
    // glyph is too large, and the canvas does not change then.
    private static bool MoveToWholePixel(SKCanvas canvas, SKPoint place, SKRect box)
    {
        const float MaximumSize = 256;
        const float HalfPixel = 0.5f;
        const float EighthOfPixel = 0.125f;
        var matrix = canvas.TotalMatrix;
        var size = matrix.MapRect(box).Size;
        if (matrix.Persp0 != 0 || matrix.Persp1 != 0 || Math.Max(size.Width, size.Height) > MaximumSize)
        {
            return false;
        }

        // The place on a horizontal or vertical line is more exact than the one across it.
        var pixel = matrix.MapPoint(place);
        var roundingX = matrix.ScaleX == 0
            ? HalfPixel
            : EighthOfPixel;
        var x = MathF.Floor(pixel.X + roundingX);
        var roundingY = matrix.SkewY == 0
            ? HalfPixel
            : EighthOfPixel;
        var y = MathF.Floor(pixel.Y + roundingY);
        canvas.SetMatrix(matrix.PostConcat(SKMatrix.CreateTranslation(x - pixel.X, y - pixel.Y)));
        return true;
    }

    private void DrawShapes(SKCanvas canvas, ushort glyph, SKPoint place, SKColor textColor, SKPaint? layer)
    {
        if (layer is null)
        {
            canvas.Save();
        }
        else
        {
            canvas.SaveLayer(FindBox(glyph, place), layer);
        }

        canvas.Translate(place);
        canvas.Concat(_matrix);
        _colors.DrawShapes(canvas, glyph, textColor);
        canvas.Restore();
    }

    private SKPoint FindPlace(int index, Vector2 origin)
    {
        return new SKPoint(origin.X + _places[index].X, origin.Y + _places[index].Y);
    }

    private SKRect FindBox(ushort glyph, SKPoint place)
    {
        var box = _matrix.MapRect(_colors.FindBox(glyph));
        box.Offset(place);
        return box;
    }
}
