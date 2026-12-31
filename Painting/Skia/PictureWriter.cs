using System;
using System.Drawing;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Creates pictures of a page in memory. The caller draws into a canvas whose origin is the corner
// of the page.
internal static class PictureWriter
{
    private const int BytesPerPixel = 4;

    // The memory has four bytes for each pixel: blue, green, red and alpha.
    public static void Draw(Rectangle area, nint pixels, int rowBytes, SKColor background, Action<SKCanvas> draw)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(area.Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(area.Height);
        ArgumentOutOfRangeException.ThrowIfLessThan(rowBytes, area.Width * BytesPerPixel);
        using var surface = SKSurface.Create(CreateInfo(area), pixels, rowBytes);
        Draw(surface.Canvas, area, background, draw);
    }

    // The bytes of a PNG file
    public static byte[] Encode(Rectangle area, SKColor background, Action<SKCanvas> draw)
    {
        const int BestQuality = 100;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(area.Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(area.Height);
        using var surface = SKSurface.Create(CreateInfo(area))
            ?? throw new InvalidOperationException($"The picture with {area.Width} × {area.Height} pixels is too large.");
        Draw(surface.Canvas, area, background, draw);
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, BestQuality);
        return data.ToArray();
    }

    private static SKImageInfo CreateInfo(Rectangle area)
    {
        return new SKImageInfo(area.Width, area.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
    }

    private static void Draw(SKCanvas canvas, Rectangle area, SKColor background, Action<SKCanvas> draw)
    {
        canvas.Clear(background);
        canvas.Translate(-area.X, -area.Y);
        draw(canvas);
    }
}
