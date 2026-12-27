using System;
using System.Numerics;
using SkiaSharp;
using Std.Html.Painting.Display;

namespace Std.Html.Painting.Skia;

// Creates the shaders for gradients and repeated images.
internal static class SkiaShaders
{
    // The angle between the start of a gradient in CSS, which is at the top, and in Skia, where it is on the right.
    private const float QuarterTurn = 90;

    // The origin is the corner of the area at the top left.
    public static SKShader? Create(PaintFill fill, Vector2 origin)
    {
        switch (fill)
        {
            case GradientFill gradient:
                return CreateGradient(gradient, SKMatrix.CreateTranslation(origin.X, origin.Y));
            case PatternFill pattern:
                return CreatePattern(pattern);
            case DrawingFill drawing:
                return CreateDrawing(drawing);
            case TransformedFill { Matrix.IsIdentity: true } transformed:
                // Skia would return the same shader again, which is disposed below.
                return Create(transformed.Fill, default);
            case TransformedFill transformed:
                using (var shader = Create(transformed.Fill, default))
                {
                    return shader?.WithLocalMatrix(transformed.Matrix.ToSkia());
                }

            default:
                throw new ArgumentException("A color does not need a shader.", nameof(fill));
        }
    }

    private static SKShader CreateGradient(GradientFill gradient, SKMatrix matrix)
    {
        var colors = new SKColorF[gradient.Stops.Length];
        var positions = new float[gradient.Stops.Length];
        for (var i = 0; i < colors.Length; i++)
        {
            colors[i] = gradient.Stops[i].Color.ToSkia();
            positions[i] = gradient.Stops[i].Position;
        }

        using var colorSpace = SKColorSpace.CreateSrgb();

        // Skia does not create a gradient without any extent. Only the last color is visible then.
        return CreateGradient(gradient, matrix, colors, colorSpace, positions) ?? SKShader.CreateColor(colors[^1], colorSpace);
    }

    private static SKShader? CreateGradient(GradientFill gradient, SKMatrix matrix, SKColorF[] colors, SKColorSpace colorSpace, float[] positions)
    {
        var mode = gradient.Spread switch
        {
            GradientSpread.Pad => SKShaderTileMode.Clamp,
            GradientSpread.Repeat => SKShaderTileMode.Repeat,
            GradientSpread.Reflect => SKShaderTileMode.Mirror,
            _ => throw new ArgumentException("The spread of the gradient is not defined.", nameof(gradient)),
        };
        switch (gradient)
        {
            case LinearGradientFill linear:
                return SKShader.CreateLinearGradient(linear.Start.ToSkia(), linear.End.ToSkia(), colors, colorSpace, positions, mode, matrix);
            case RadialGradientFill radial:
                var center = radial.EndCenter;
                var ellipse = SKMatrix.CreateScale(1, 1 / radial.AspectRatio, center.X, center.Y);
                return SKShader.CreateTwoPointConicalGradient(
                    radial.StartCenter.ToSkia(),
                    radial.StartRadius,
                    center.ToSkia(),
                    radial.EndRadius,
                    colors,
                    colorSpace,
                    positions,
                    mode,
                    matrix.PreConcat(ellipse));
            case ConicGradientFill conic:
                var rotation = SKMatrix.CreateRotationDegrees(conic.Rotation - QuarterTurn, conic.Center.X, conic.Center.Y);
                return SKShader.CreateSweepGradient(
                    conic.Center.ToSkia(),
                    colors,
                    colorSpace,
                    positions,
                    mode,
                    conic.StartAngle,
                    conic.EndAngle,
                    matrix.PreConcat(rotation));
            default:
                throw new ArgumentException("The kind of gradient is not defined.", nameof(gradient));
        }
    }

    private static SKShader CreateDrawing(DrawingFill fill)
    {
        var bounds = new SKRect(0, 0, fill.Size.X, fill.Size.Y);
        using var recorder = new SKPictureRecorder();
        SkiaPainter.Draw(recorder.BeginRecording(bounds), fill.Drawing);
        using var recording = recorder.EndRecording();
        return recording.ToShader(SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, SKFilterMode.Linear, SKMatrix.Identity, bounds);
    }

    private static SKShader? CreatePattern(PatternFill pattern)
    {
        var tile = pattern.Tile;
        var hasGaps = pattern.Distance.X != tile.Width || pattern.Distance.Y != tile.Height;
        if (pattern.Image is BitmapImage image && !hasGaps)
        {
            var scale = SKMatrix.CreateScaleTranslation(tile.Width / image.Width, tile.Height / image.Height, tile.Left, tile.Top);
            using var frame = image.GetCurrentFrame();
            return frame.Pixels.ToShader(SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, SkiaConversions.GetSampling(pattern.IsPixelated), scale);
        }

        // The picture has the size of a tile with the gap after it.
        var bounds = new SKRect(0, 0, pattern.Distance.X, pattern.Distance.Y);
        using var recorder = new SKPictureRecorder();
        var canvas = recorder.BeginRecording(bounds);
        var area = new SKRect(0, 0, tile.Width, tile.Height);
        if (pattern.Image is BitmapImage bitmap)
        {
            using var frame = bitmap.GetCurrentFrame();
            canvas.DrawImage(frame.Pixels, area, SkiaConversions.GetSampling(pattern.IsPixelated));
        }
        else if (pattern.Image is DrawnImage drawn)
        {
            if (hasGaps)
            {
                canvas.ClipRect(area);
            }

            canvas.Scale(tile.Width / drawn.Width, tile.Height / drawn.Height);
            SkiaPainter.Draw(canvas, drawn.Drawing);
        }
        else if (pattern.Gradient is { } gradient)
        {
            using var paint = new SKPaint();
            using var shader = CreateGradient(gradient, SKMatrix.Identity);
            paint.Shader = shader;
            canvas.DrawRect(area, paint);
        }

        using var recording = recorder.EndRecording();
        return recording.ToShader(
            SKShaderTileMode.Repeat,
            SKShaderTileMode.Repeat,
            SKFilterMode.Linear,
            SKMatrix.CreateTranslation(tile.Left, tile.Top),
            bounds);
    }
}
