using System;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Gradients;
using HyperText.Painting.Display;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Creates the shaders for gradients and repeated images.
internal static class SkiaShaders
{
    // The angle between the start of a gradient in CSS, which is at the top, and in Skia, where it
    // is on the right.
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

        // Skia does not create a gradient with an extent of zero. Only the last color is visible
        // then.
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
        SkiaPainter.DrawForPicture(recorder.BeginRecording(bounds), fill.Drawing);
        using var recording = recorder.EndRecording();
        return recording.ToShader(SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, SKFilterMode.Linear, SKMatrix.Identity, bounds);
    }

    private static SKShader CreatePattern(PatternFill pattern)
    {
        return pattern switch
        {
            { Image: BitmapImage bitmap } => CreateBitmapPattern(pattern, bitmap),
            { Image: DrawnImage drawn } => CreateDrawnPattern(pattern, drawn),
            { Gradient: { } gradient } => CreateGradientPattern(pattern, gradient),
            _ => throw new ArgumentException("The kind of image is not defined.", nameof(pattern)),
        };
    }

    private static SKShader CreateBitmapPattern(PatternFill pattern, BitmapImage bitmap)
    {
        var tile = pattern.Tile;
        var whole = new PaintRect(0, 0, bitmap.Width, bitmap.Height);
        var source = pattern.Source ?? whole;
        var sampling = SkiaConversions.GetSampling(pattern.IsPixelated);
        using var frame = bitmap.GetCurrentFrame();
        if (source == whole && !HasGaps(pattern))
        {
            var scale = tile.Size / whole.Size;
            var matrix = SKMatrix.CreateScaleTranslation(scale.X, scale.Y, tile.Left, tile.Top);
            return frame.Pixels.ToShader(SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, sampling, matrix);
        }

        using var recorder = new SKPictureRecorder();
        var canvas = recorder.BeginRecording(FindTileBounds(pattern, source));
        canvas.DrawPart(frame.Pixels, source, new PaintRect(0, 0, source.Width, source.Height), pattern.IsPixelated);
        return CreateScaledPattern(pattern, recorder, source);
    }

    private static SKShader CreateGradientPattern(PatternFill pattern, GradientFill gradient)
    {
        var source = pattern.Source ?? new PaintRect(0, 0, pattern.Tile.Width, pattern.Tile.Height);
        using var recorder = new SKPictureRecorder();
        var canvas = recorder.BeginRecording(FindTileBounds(pattern, source));
        using var paint = new SKPaint();
        using var shader = CreateGradient(gradient, SKMatrix.CreateTranslation(-source.Left, -source.Top));
        paint.Shader = shader;
        canvas.DrawRect(new SKRect(0, 0, source.Width, source.Height), paint);
        return CreateScaledPattern(pattern, recorder, source);
    }

    // A tile with the gap after it, in the pixels of the image
    private static SKRect FindTileBounds(PatternFill pattern, PaintRect source)
    {
        var size = pattern.Distance * source.Size / pattern.Tile.Size;
        return new SKRect(0, 0, size.X, size.Y);
    }

    private static SKShader CreateScaledPattern(PatternFill pattern, SKPictureRecorder recorder, PaintRect source)
    {
        var tile = pattern.Tile;
        var scale = tile.Size / source.Size;
        using var recording = recorder.EndRecording();
        return recording.ToShader(
            SKShaderTileMode.Repeat,
            SKShaderTileMode.Repeat,
            SKFilterMode.Linear,
            SKMatrix.CreateScaleTranslation(scale.X, scale.Y, tile.Left, tile.Top),
            FindTileBounds(pattern, source));
    }

    // The steps of a drawing do not have a resolution, so the recording has the size of the tile on
    // the screen.
    private static SKShader CreateDrawnPattern(PatternFill pattern, DrawnImage drawn)
    {
        var tile = pattern.Tile;
        var source = pattern.Source ?? new PaintRect(0, 0, drawn.Width, drawn.Height);
        var bounds = new SKRect(0, 0, pattern.Distance.X, pattern.Distance.Y);
        using var recorder = new SKPictureRecorder();
        var canvas = recorder.BeginRecording(bounds);
        if (HasGaps(pattern) || pattern.Source is not null)
        {
            canvas.ClipRect(new SKRect(0, 0, tile.Width, tile.Height));
        }

        canvas.Scale(tile.Width / source.Width, tile.Height / source.Height);
        canvas.Translate(-source.Left, -source.Top);
        SkiaPainter.DrawForPicture(canvas, drawn.GetCurrentDrawing());
        using var recording = recorder.EndRecording();
        return recording.ToShader(
            SKShaderTileMode.Repeat,
            SKShaderTileMode.Repeat,
            SKFilterMode.Linear,
            SKMatrix.CreateTranslation(tile.Left, tile.Top),
            bounds);
    }

    private static bool HasGaps(PatternFill pattern)
    {
        return pattern.Distance != pattern.Tile.Size;
    }
}
