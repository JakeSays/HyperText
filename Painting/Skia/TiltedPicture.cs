using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Draws the steps that Skia cannot draw with perspective, such as blurred shadows and filters. As
// in Chrome, the steps first become a picture of their plane as seen from the front, and only the
// finished picture is tilted.
internal static class TiltedPicture
{
    // Whether Skia can only draw this step on a plane that is parallel to the screen.
    public static bool NeedsPicture(PaintStep step)
    {
        return step is LayerStep { Filter: not null } or FillStep { Blur: > 0 } or RingStep { Blur: > 0 } or GlyphStep { Blur: > 0 };
    }

    public static bool HasPerspective(SKCanvas canvas)
    {
        var matrix = canvas.TotalMatrix;
        return matrix.Persp0 != 0 || matrix.Persp1 != 0;
    }

    // The number of steps that belong together: a layer needs everything inside of it.
    public static int CountSteps(ImmutableArray<PaintStep> steps, int start)
    {
        if (steps[start] is not LayerStep)
        {
            return 1;
        }

        var depth = 0;
        for (var i = start; i < steps.Length; i++)
        {
            depth += steps[i] switch
            {
                SaveStep or LayerStep => 1,
                RestoreStep => -1,
                _ => 0,
            };
            if (depth == 0)
            {
                return i - start + 1;
            }
        }

        return steps.Length - start;
    }

    public static void Draw(SKCanvas canvas, DisplayList content, bool isScreen)
    {
        var area = DisplayListMeasurer.Measure(content).RoundUp();
        if (area.IsEmpty)
        {
            return;
        }

        var scale = FindScale(canvas.TotalMatrix, area);
        var info = new SKImageInfo((int)MathF.Ceiling(area.Width * scale), (int)MathF.Ceiling(area.Height * scale));
        using var surface = SKSurface.Create(info);
        if (surface is null)
        {
            return;
        }

        surface.Canvas.Scale(scale);
        surface.Canvas.Translate(-area.Left, -area.Top);
        if (isScreen)
        {
            SkiaPainter.Draw(surface.Canvas, content);
        }
        else
        {
            SkiaPainter.DrawForPaper(surface.Canvas, content);
        }

        using var picture = surface.Snapshot();
        using var paint = new SKPaint
        {
            IsAntialias = true,
            BlendMode = content.Steps[0] is LayerStep layer
                ? layer.BlendMode.ToSkia()
                : SKBlendMode.SrcOver,
        };
        var destination = PaintRect.FromSize(area.Left, area.Top, info.Width / scale, info.Height / scale);
        canvas.DrawImage(picture, SKRect.Create(info.Width, info.Height), destination.ToSkia(), SkiaConversions.GetSampling(false), paint);
    }

    // How many pixels of the picture are necessary for a unit of the plane, so that the closest
    // part is still sharp. A huge plane is less sharp instead of needing much memory.
    private static float FindScale(SKMatrix matrix, PaintRect area)
    {
        const float MaximumScale = 4;
        const float MaximumPixelCount = 16_000_000;
        var scale = 1f;
        foreach (var point in (ReadOnlySpan<Vector2>)[area.Center, area.TopLeft, area.TopRight, area.BottomRight, area.BottomLeft])
        {
            var depth = (matrix.Persp0 * point.X) + (matrix.Persp1 * point.Y) + matrix.Persp2;
            if (depth <= 0)
            {
                continue;
            }

            // The change of the place on the screen for a small step on the plane
            var place = matrix.MapPoint(point.ToSkia());
            var horizontal = new Vector2(matrix.ScaleX - (place.X * matrix.Persp0), matrix.SkewY - (place.Y * matrix.Persp0)) / depth;
            var vertical = new Vector2(matrix.SkewX - (place.X * matrix.Persp1), matrix.ScaleY - (place.Y * matrix.Persp1)) / depth;
            scale = float.Max(scale, float.Max(horizontal.Length(), vertical.Length()));
        }

        // Skia draws the blurred shadows of rectangles too weakly if the scale is not a whole
        // number.
        scale = float.Min(MathF.Round(scale), MaximumScale);
        var pixelCount = area.Width * area.Height * scale * scale;
        return pixelCount > MaximumPixelCount
            ? scale * MathF.Sqrt(MaximumPixelCount / pixelCount)
            : scale;
    }
}
