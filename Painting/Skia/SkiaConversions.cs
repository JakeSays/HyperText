using System;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Paths;
using HyperText.Painting.Display;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Translates the types of the display list to those of Skia.
internal static class SkiaConversions
{
    public static SKRect ToSkia(this PaintRect rect)
    {
        return new SKRect(rect.Left, rect.Top, rect.Right, rect.Bottom);
    }

    public static SKRoundRect ToSkia(this RoundedRect shape)
    {
        var result = new SKRoundRect();
        var radii = shape.Radii;
        result.SetRectRadii(shape.Rect.ToSkia(), [ToSkia(radii.TopLeft), ToSkia(radii.TopRight), ToSkia(radii.BottomRight), ToSkia(radii.BottomLeft)]);
        return result;
    }

    public static SKPoint ToSkia(this Vector2 point)
    {
        return new SKPoint(point.X, point.Y);
    }

    public static Vector2 ToVector(this SKPoint point)
    {
        return new Vector2(point.X, point.Y);
    }

    public static SKColorF ToSkia(this PaintColor color)
    {
        return new SKColorF(color.Channels.X, color.Channels.Y, color.Channels.Z, color.Alpha);
    }

    public static SKMatrix ToSkia(this Matrix3x2 matrix)
    {
        return new SKMatrix(matrix.M11, matrix.M21, matrix.M31, matrix.M12, matrix.M22, matrix.M32, 0, 0, 1);
    }

    public static SKStrokeCap ToSkia(this LineCap cap)
    {
        return cap switch
        {
            LineCap.Butt => SKStrokeCap.Butt,
            LineCap.Round => SKStrokeCap.Round,
            LineCap.Square => SKStrokeCap.Square,
            _ => throw new ArgumentOutOfRangeException(nameof(cap), cap, "The shape is not defined."),
        };
    }

    public static SKStrokeJoin ToSkia(this LineJoin join)
    {
        return join switch
        {
            LineJoin.Miter => SKStrokeJoin.Miter,
            LineJoin.Round => SKStrokeJoin.Round,
            LineJoin.Bevel => SKStrokeJoin.Bevel,
            _ => throw new ArgumentOutOfRangeException(nameof(join), join, "The shape is not defined."),
        };
    }

    public static SKMatrix44 ToSkia(this Matrix4x4 matrix)
    {
        return new SKMatrix44(
            matrix.M11,
            matrix.M12,
            matrix.M13,
            matrix.M14,
            matrix.M21,
            matrix.M22,
            matrix.M23,
            matrix.M24,
            matrix.M31,
            matrix.M32,
            matrix.M33,
            matrix.M34,
            matrix.M41,
            matrix.M42,
            matrix.M43,
            matrix.M44);
    }

    public static SKBlendMode ToSkia(this PaintBlendMode mode)
    {
        return mode switch
        {
            PaintBlendMode.Normal => SKBlendMode.SrcOver,
            PaintBlendMode.Mask => SKBlendMode.DstIn,
            PaintBlendMode.Clear => SKBlendMode.Clear,
            PaintBlendMode.Copy => SKBlendMode.Src,
            PaintBlendMode.SourceIn => SKBlendMode.SrcIn,
            PaintBlendMode.SourceOut => SKBlendMode.SrcOut,
            PaintBlendMode.SourceAtop => SKBlendMode.SrcATop,
            PaintBlendMode.DestinationOver => SKBlendMode.DstOver,
            PaintBlendMode.DestinationOut => SKBlendMode.DstOut,
            PaintBlendMode.DestinationAtop => SKBlendMode.DstATop,
            PaintBlendMode.ExclusiveOr => SKBlendMode.Xor,
            PaintBlendMode.Multiply => SKBlendMode.Multiply,
            PaintBlendMode.Screen => SKBlendMode.Screen,
            PaintBlendMode.Overlay => SKBlendMode.Overlay,
            PaintBlendMode.Darken => SKBlendMode.Darken,
            PaintBlendMode.Lighten => SKBlendMode.Lighten,
            PaintBlendMode.ColorDodge => SKBlendMode.ColorDodge,
            PaintBlendMode.ColorBurn => SKBlendMode.ColorBurn,
            PaintBlendMode.HardLight => SKBlendMode.HardLight,
            PaintBlendMode.SoftLight => SKBlendMode.SoftLight,
            PaintBlendMode.Difference => SKBlendMode.Difference,
            PaintBlendMode.Exclusion => SKBlendMode.Exclusion,
            PaintBlendMode.Hue => SKBlendMode.Hue,
            PaintBlendMode.Saturation => SKBlendMode.Saturation,
            PaintBlendMode.Color => SKBlendMode.Color,
            PaintBlendMode.Luminosity => SKBlendMode.Luminosity,
            PaintBlendMode.Add => SKBlendMode.Plus,
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "The mode is not defined."),
        };
    }

    // Draws a part of an image, but not the pixels around it. Skia would otherwise mix them with
    // those at the edges.
    public static void DrawPart(this SKCanvas canvas, SKImage image, PaintRect source, PaintRect destination, bool isPixelated, SKPaint? paint = null)
    {
        var sampling = GetSampling(isPixelated);
        var whole = new PaintRect(0, 0, image.Width, image.Height);
        var pixels = source.RoundUp().Intersect(whole);
        if (pixels == whole || pixels.IsEmpty)
        {
            canvas.DrawImage(image, source.ToSkia(), destination.ToSkia(), sampling, paint);
            return;
        }

        using var part = image.Subset(SKRectI.Create((int)pixels.Left, (int)pixels.Top, (int)pixels.Width, (int)pixels.Height));
        canvas.DrawImage(part, source.Move(-pixels.Left, -pixels.Top).ToSkia(), destination.ToSkia(), sampling, paint);
    }

    public static SKSamplingOptions GetSampling(bool isPixelated)
    {
        return isPixelated
            ? new SKSamplingOptions(SKFilterMode.Nearest)
            : new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Nearest);
    }
}
