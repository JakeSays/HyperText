using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Painting.Filters;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Creates the filters of Skia. Filters that others share are only created once, so that Skia
// calculates them once.
internal sealed class SkiaFilters : IDisposable
{
    private readonly Dictionary<PaintFilter, SKImageFilter?> _filters = [];

    // The objects that the filters need only while they are created
    private readonly List<IDisposable> _parts = [];

    public SKImageFilter? GetFilter(PaintFilter? filter)
    {
        if (filter is null)
        {
            return null;
        }

        if (!_filters.TryGetValue(filter, out var result))
        {
            result = Create(filter);
            _filters.Add(filter, result);
        }

        return result;
    }

    public void Dispose()
    {
        foreach (var filter in _filters.Values)
        {
            filter?.Dispose();
        }

        foreach (var part in _parts)
        {
            part.Dispose();
        }

        _filters.Clear();
        _parts.Clear();
    }

    private SKImageFilter? Create(PaintFilter filter)
    {
        var first = filter.Inputs.IsEmpty
            ? null
            : GetFilter(filter.Inputs[0]);
        switch (filter)
        {
            case ColorMatrixFilter colors:
                return Create(SKColorFilter.CreateColorMatrix(colors.Matrix.AsSpan()), first, filter.Area);
            case ColorTableFilter table:
                var tableFilter = SKColorFilter.CreateTable(table.Alpha.AsSpan(), table.Red.AsSpan(), table.Green.AsSpan(), table.Blue.AsSpan());
                return Create(tableFilter, first, filter.Area);
            case ColorSpaceFilter space:
                var spaceFilter = space.IsLinearResult
                    ? SKColorFilter.CreateSrgbToLinearGamma()
                    : SKColorFilter.CreateLinearToSrgbGamma();
                return Create(spaceFilter, first, filter.Area);
            case FloodFilter flood:
                return Create(SKColorFilter.CreateBlendMode(ToSkia(flood.Color), SKBlendMode.Src), first, filter.Area);
            case BlurFilter blur:
                return filter.Area is { } blurArea
                    ? SKImageFilter.CreateBlur(blur.Deviation.X, blur.Deviation.Y, first, blurArea.ToSkia())
                    : SKImageFilter.CreateBlur(blur.Deviation.X, blur.Deviation.Y, first);
            case ShadowFilter shadow:
                return CreateShadow(shadow, first);
            case BlendFilter blend:
                var background = GetFilter(filter.Inputs[1]);
                return filter.Area is { } blendArea
                    ? SKImageFilter.CreateBlendMode(blend.Mode.ToSkia(), background, first, blendArea.ToSkia())
                    : SKImageFilter.CreateBlendMode(blend.Mode.ToSkia(), background, first);
            case ArithmeticFilter arithmetic:
                return CreateArithmetic(arithmetic, first);
            case ConvolutionFilter convolution:
                return CreateConvolution(convolution, first);
            case DisplacementFilter displacement:
                return CreateDisplacement(displacement, first);
            case LightingFilter lighting:
                return CreateLighting(lighting, first);
            case MergeFilter:
                return CreateMerge(filter);
            case MorphologyFilter morphology:
                return CreateMorphology(morphology, first);
            case OffsetFilter offset:
                return filter.Area is { } offsetArea
                    ? SKImageFilter.CreateOffset(offset.Offset.X, offset.Offset.Y, first, offsetArea.ToSkia())
                    : SKImageFilter.CreateOffset(offset.Offset.X, offset.Offset.Y, first);
            case MatrixFilter matrix:
                return SKImageFilter.CreateMatrix(matrix.Matrix.ToSkia(), new SKSamplingOptions(SKFilterMode.Linear), first);
            case TileFilter tile:
                return SKImageFilter.CreateTile(tile.Source.ToSkia(), tile.Destination.ToSkia(), first);
            case TurbulenceFilter turbulence:
                return CreateTurbulence(turbulence);
            case DrawingFilter drawing:
                return CreateDrawing(drawing);
            case BitmapFilter bitmap:
                using (var frame = bitmap.Image.GetCurrentFrame())
                {
                    return SKImageFilter.CreateImage(
                        frame.Pixels,
                        bitmap.Source.ToSkia(),
                        bitmap.Destination.ToSkia(),
                        new SKSamplingOptions(SKCubicResampler.Mitchell));
                }

            default:
                throw new ArgumentException($"The filter {filter.GetType().Name} is not defined.", nameof(filter));
        }
    }

    private SKImageFilter? Create(SKColorFilter? colorFilter, SKImageFilter? input, PaintRect? area)
    {
        if (colorFilter is null)
        {
            return input;
        }

        _parts.Add(colorFilter);
        return area is { } rect
            ? SKImageFilter.CreateColorFilter(colorFilter, input, rect.ToSkia())
            : SKImageFilter.CreateColorFilter(colorFilter, input);
    }

    private static SKImageFilter? CreateShadow(ShadowFilter shadow, SKImageFilter? input)
    {
        var offset = shadow.Offset;
        var deviation = shadow.Deviation;
        var color = ToSkia(shadow.Color);
        return shadow.Area is { } area
            ? SKImageFilter.CreateDropShadow(offset.X, offset.Y, deviation.X, deviation.Y, color, input, area.ToSkia())
            : SKImageFilter.CreateDropShadow(offset.X, offset.Y, deviation.X, deviation.Y, color, input);
    }

    private SKImageFilter? CreateArithmetic(ArithmeticFilter filter, SKImageFilter? foreground)
    {
        var factors = filter.Factors;
        var background = GetFilter(filter.Inputs[1]);
        return filter.Area is { } area
            ? SKImageFilter.CreateArithmetic(
                factors.X,
                factors.Y,
                factors.Z,
                factors.W,
                filter.HasValidColors,
                background,
                foreground,
                area.ToSkia())
            : SKImageFilter.CreateArithmetic(factors.X, factors.Y, factors.Z, factors.W, filter.HasValidColors, background, foreground);
    }

    private static SKImageFilter? CreateConvolution(ConvolutionFilter filter, SKImageFilter? input)
    {
        var size = new SKSizeI(filter.Width, filter.Height);
        var target = new SKPointI(filter.TargetX, filter.TargetY);
        var mode = filter.EdgeMode switch
        {
            SvgEdgeMode.Duplicate => SKShaderTileMode.Clamp,
            SvgEdgeMode.Wrap => SKShaderTileMode.Repeat,
            SvgEdgeMode.None => SKShaderTileMode.Decal,
            _ => throw new ArgumentException("The mode of the filter is not defined.", nameof(filter)),
        };
        var kernel = filter.Kernel.AsSpan();
        return filter.Area is { } area
            ? SKImageFilter.CreateMatrixConvolution(
                size,
                kernel,
                filter.Gain,
                filter.Bias,
                target,
                mode,
                !filter.PreservesAlpha,
                input,
                area.ToSkia())
            : SKImageFilter.CreateMatrixConvolution(size, kernel, filter.Gain, filter.Bias, target, mode, !filter.PreservesAlpha, input);
    }

    private SKImageFilter? CreateDisplacement(DisplacementFilter filter, SKImageFilter? input)
    {
        var x = ToSkia(filter.HorizontalChannel);
        var y = ToSkia(filter.VerticalChannel);

        // This input is not optional, so another filter has to stand for the pixels of the layer.
        var displacement = GetFilter(filter.Inputs[1] ?? new ColorMatrixFilter(null, FilterMatrices.Identity))!;
        return filter.Area is { } area
            ? SKImageFilter.CreateDisplacementMapEffect(x, y, filter.Scale, displacement, input, area.ToSkia())
            : SKImageFilter.CreateDisplacementMapEffect(x, y, filter.Scale, displacement, input);
    }

    private static SKImageFilter? CreateLighting(LightingFilter filter, SKImageFilter? input)
    {
        var source = filter.Source;
        var position = ToSkia(source.Position);
        var target = ToSkia(source.Target);
        var color = ToSkia(filter.Color);
        var scale = filter.SurfaceScale;
        var reflection = filter.Reflection;
        var area = (filter.Area ?? default).ToSkia();
        switch (source.Kind)
        {
            case LightSourceKind.Distant:
                return filter.Shininess is { } distantShininess
                    ? SKImageFilter.CreateDistantLitSpecular(position, color, scale, reflection, distantShininess, input, area)
                    : SKImageFilter.CreateDistantLitDiffuse(position, color, scale, reflection, input, area);
            case LightSourceKind.Point:
                return filter.Shininess is { } pointShininess
                    ? SKImageFilter.CreatePointLitSpecular(position, color, scale, reflection, pointShininess, input, area)
                    : SKImageFilter.CreatePointLitDiffuse(position, color, scale, reflection, input, area);
            case LightSourceKind.Spot:
                return filter.Shininess is { } spotShininess
                    ? SKImageFilter.CreateSpotLitSpecular(
                        position,
                        target,
                        source.Focus,
                        source.ConeAngle,
                        color,
                        scale,
                        reflection,
                        spotShininess,
                        input,
                        area)
                    : SKImageFilter.CreateSpotLitDiffuse(
                        position,
                        target,
                        source.Focus,
                        source.ConeAngle,
                        color,
                        scale,
                        reflection,
                        input,
                        area);
            default:
                throw new ArgumentException("The source of the light is not defined.", nameof(filter));
        }
    }

    private SKImageFilter? CreateMerge(PaintFilter filter)
    {
        var inputs = new SKImageFilter?[filter.Inputs.Length];
        for (var i = 0; i < inputs.Length; i++)
        {
            inputs[i] = GetFilter(filter.Inputs[i]);
        }

        return filter.Area is { } area
            ? SKImageFilter.CreateMerge(inputs!, area.ToSkia())
            : SKImageFilter.CreateMerge(inputs!);
    }

    private static SKImageFilter? CreateMorphology(MorphologyFilter filter, SKImageFilter? input)
    {
        var radius = filter.Radius;
        var area = (filter.Area ?? default).ToSkia();
        return filter.IsDilation
            ? SKImageFilter.CreateDilate(radius.X, radius.Y, input, area)
            : SKImageFilter.CreateErode(radius.X, radius.Y, input, area);
    }

    private SKImageFilter? CreateTurbulence(TurbulenceFilter filter)
    {
        var frequency = filter.Frequency;
        var tileSize = filter.TileSize is { } size
            ? new SKPointI((int)size.X, (int)size.Y)
            : SKPointI.Empty;
        var shader = filter.IsFractalNoise
            ? SKShader.CreatePerlinNoiseFractalNoise(frequency.X, frequency.Y, filter.OctaveCount, filter.Seed, tileSize)
            : SKShader.CreatePerlinNoiseTurbulence(frequency.X, frequency.Y, filter.OctaveCount, filter.Seed, tileSize);
        if (shader is null)
        {
            return null;
        }

        _parts.Add(shader);
        return filter.Area is { } area
            ? SKImageFilter.CreateShader(shader, false, area.ToSkia())
            : SKImageFilter.CreateShader(shader);
    }

    private SKImageFilter? CreateDrawing(DrawingFilter filter)
    {
        var area = (filter.Area ?? default).ToSkia();
        using var recorder = new SKPictureRecorder();
        SkiaPainter.DrawForPicture(recorder.BeginRecording(area), filter.Drawing);
        var picture = recorder.EndRecording();
        _parts.Add(picture);
        return SKImageFilter.CreatePicture(picture, area);
    }

    // Skia does not have more precise colors for filters.
    private static SKColor ToSkia(PaintColor color)
    {
        return (SKColor)color.ToSkia();
    }

    private static SKPoint3 ToSkia(Vector3 point)
    {
        return new SKPoint3(point.X, point.Y, point.Z);
    }

    private static SKColorChannel ToSkia(SvgColorChannel channel)
    {
        return channel switch
        {
            SvgColorChannel.Red => SKColorChannel.R,
            SvgColorChannel.Green => SKColorChannel.G,
            SvgColorChannel.Blue => SKColorChannel.B,
            SvgColorChannel.Alpha => SKColorChannel.A,
            _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, "The channel is not defined."),
        };
    }
}
