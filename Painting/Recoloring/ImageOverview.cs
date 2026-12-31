using System.Runtime.CompilerServices;
using HyperText.Css.Colors;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using SkiaSharp;

namespace HyperText.Painting.Recoloring;

// Which parts of an image are transparent, and which are dark. A small copy of the image is enough
// to find this out.
internal sealed class ImageOverview
{
    // The images stay the same while the user reads or writes, so this only happens once for each
    // of them.
    private static readonly ConditionalWeakTable<object, ImageOverview> Overviews = [];

    // The share of the area that covers what is behind it, from 0 to 1
    public float Coverage { get; }

    // The share of the visible parts that would disappear on a dark background
    public float DarkShare { get; }

    // Whether the image hides what is behind it, so that text in front of it depends on the image.
    public bool IsBackground => Coverage > 0.5f;

    // Whether the image relies on a light background. Photos with round corners also have some
    // transparent parts.
    public bool NeedsLightBackground => Coverage is > 0 and < 0.9f && DarkShare > 0.5f;

    private ImageOverview(float coverage, float darkShare)
    {
        Coverage = coverage;
        DarkShare = darkShare;
    }

    public static ImageOverview Create(PaintImage image)
    {
        var key = image is BitmapImage bitmap
            ? (object)bitmap.FirstFrame
            : image.Drawing ?? DisplayList.Empty;
        if (!Overviews.TryGetValue(key, out var overview))
        {
            overview = Analyze(image);
            Overviews.AddOrUpdate(key, overview);
        }

        return overview;
    }

    private static ImageOverview Analyze(PaintImage image)
    {
        const int Size = 32;
        const float DarkLuminance = 0.12f;
        using var copy = new SKBitmap(new SKImageInfo(Size, Size, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        using (var canvas = new SKCanvas(copy))
        {
            canvas.Clear(SKColors.Transparent);
            if (image is BitmapImage { FirstFrame: { } bitmap })
            {
                canvas.DrawImage(bitmap, new SKRect(0, 0, Size, Size), SkiaConversions.GetSampling(false));
            }
            else if (image.Drawing is { } drawing && image is { Width: > 0, Height: > 0 })
            {
                canvas.Scale(Size / image.Width, Size / image.Height);
                SkiaPainter.Draw(canvas, drawing);
            }
        }

        var visible = 0f;
        var dark = 0f;
        foreach (var pixel in copy.Pixels)
        {
            var alpha = (float)pixel.Alpha / byte.MaxValue;
            var color = PaintColor.Create(CssColor.CreateFromBytes((uint)pixel));
            visible += alpha;
            dark += color.GetLuminance() < DarkLuminance
                ? alpha
                : 0;
        }

        var darkShare = visible > 0
            ? dark / visible
            : 0;
        return new ImageOverview(visible / copy.Pixels.Length, darkShare);
    }
}
