using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Images.Avif;
using SkiaSharp;

namespace HyperText.Painting.Images.Avif;

// Adapts pictures that contain light brighter than white to a usual screen, with the method of
// Skia. Everything becomes darker, and the brightest parts even more, so that their details stay
// visible.
internal sealed class BrightColors : LightConverter
{
    private const float LargestRatio = 64;

    private readonly LightReader _reader;
    private readonly Matrix4x4 _toScreenColors;

    // Points of a curve for the brightest of the three colors. A point consists of the light, the
    // logarithm of the factor, and the slope.
    private readonly ImmutableArray<Vector3> _curve;

    private BrightColors(ColorDescription colors, float peak)
    {
        _reader = new LightReader(colors);
        _toScreenColors = PictureColorSpace.CreateMatrix(SKColorSpaceXyz.Rec2020, SKColorSpaceXyz.Srgb);
        _curve = CreateCurve(Math.Clamp(peak / LightReader.WhiteBrightness, 1, LargestRatio));
    }

    // The result is null for all pictures that are not brighter than white. A peak of 0 means that
    // it is unknown.
    public static BrightColors? Create(ColorDescription colors, int peak)
    {
        var usedPeak = peak == 0
            ? LightReader.UsualPeak
            : peak;
        return colors.Transfer is TransferCharacteristics.PerceptualQuantizer or TransferCharacteristics.HybridLogGamma
            ? new BrightColors(colors, usedPeak)
            : null;
    }

    public override void ConvertRow(int row, ReadOnlySpan<Vector4> source, Span<uint> target)
    {
        for (var i = 0; i < target.Length; i++)
        {
            var light = _reader.ReadLight(source[i]);
            light *= FindFactor(Math.Max(light.X, Math.Max(light.Y, light.Z)));
            target[i] = CreatePixel(Vector3.Transform(light, _toScreenColors));
        }
    }

    // The curve of the standard SMPTE ST 2094-50, annex C, for a screen that cannot display more
    // than white
    private static ImmutableArray<Vector3> CreateCurve(float peak)
    {
        const int PointCount = 8;
        const float Kappa = 0.65f;
        const float LargestReduction = 0.5f;
        var strength = Math.Min(MathF.Log2(peak) / MathF.Log2(LightReader.UsualPeak / LightReader.WhiteBrightness), 1);

        // Everything up to white becomes darker by the same factor. The rest shares the room that
        // this creates.
        var knee = new Vector2(1, 1 - (LargestReduction * strength));
        var end = new Vector2(peak, 1);
        var middle = ((1 - Kappa) * knee) + (Kappa * new Vector2(1 / knee.Y, 1));
        var a = knee - (2 * middle) + end;
        var b = 2 * (middle - knee);
        var points = ImmutableArray.CreateBuilder<Vector3>(PointCount);
        for (var i = 0; i < PointCount; i++)
        {
            var t = i / (PointCount - 1f);
            var point = knee + (t * (b + (t * a)));
            var slope = ((2 * a.Y * t) + b.Y) / ((2 * a.X * t) + b.X);
            var logarithmSlope = ((point.X * slope) - point.Y) / (MathF.Log(2) * point.X * point.Y);
            points.Add(new Vector3(point.X, MathF.Log2(point.Y / point.X), logarithmSlope));
        }

        return points.MoveToImmutable();
    }

    private float FindFactor(float light)
    {
        if (light <= _curve[0].X)
        {
            return float.Exp2(_curve[0].Y);
        }

        var last = _curve[^1];
        if (light >= last.X)
        {
            return float.Exp2(last.Y + MathF.Log2(last.X / light));
        }

        var i = 1;
        while (light >= _curve[i].X)
        {
            i++;
        }

        // A polynomial between two points with their slopes
        var start = _curve[i - 1];
        var end = _curve[i];
        var width = end.X - start.X;
        var startSlope = start.Z * width;
        var endSlope = end.Z * width;
        var t = (light - start.X) / width;
        var cubic = (2 * start.Y) + startSlope - (2 * end.Y) + endSlope;
        var square = (-3 * start.Y) + (3 * end.Y) - (2 * startSlope) - endSlope;
        return float.Exp2((((((cubic * t) + square) * t) + startSlope) * t) + start.Y);
    }
}
