using System;
using SkiaSharp;

namespace HyperText.Painting.Fonts.Colors;

// The pixels of a colorful glyph in a certain size
internal sealed class ColorGlyphImage : IDisposable
{
    private readonly SKImage? _image;

    // The place of the upper left pixel, relative to the start of the glyph on the baseline
    private readonly SKPointI _corner;

    public long ByteCount => _image?.Info.BytesSize64 ?? 0;

    // The matrix converts the units of the font to pixels, and the start of the glyph stays at zero. An empty box stands for an invisible glyph.
    public ColorGlyphImage(SKPicture picture, SKRect box, SKMatrix matrix)
    {
        var area = SKRectI.Ceiling(matrix.MapRect(box), true);
        if (area.IsEmpty)
        {
            return;
        }

        _corner = area.Location;
        using var surface = SKSurface.Create(new SKImageInfo(area.Width, area.Height, SKImageInfo.PlatformColorType, SKAlphaType.Premul));
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.Translate(-area.Left, -area.Top);
        surface.Canvas.Concat(matrix);
        surface.Canvas.DrawPicture(picture);
        _image = surface.Snapshot();
    }

    public void Dispose()
    {
        _image?.Dispose();
    }

    // Draws the glyph. The coordinates of the canvas have to be pixels.
    public void Draw(SKCanvas canvas, SKPointI place, SKPaint? paint)
    {
        if (_image is not null)
        {
            canvas.DrawImage(_image, place.X + _corner.X, place.Y + _corner.Y, SKSamplingOptions.Default, paint);
        }
    }
}
