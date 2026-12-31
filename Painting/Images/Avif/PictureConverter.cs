using System;
using System.Numerics;
using System.Runtime.InteropServices;
using HyperText.Layout.Images.Avif;
using SkiaSharp;

namespace HyperText.Painting.Images.Avif;

// Turns a decoded picture and its transparency into a bitmap.
internal static class PictureConverter
{
    private const int ByteBits = 8;

    // The colors of the result are premultiplied, and have the color space from the parameter. The
    // converter is null for pictures that are not brighter than white. The result is null if
    // browsers do not support the colors of the picture.
    public static SKBitmap? Convert(
        YuvPicture picture,
        YuvPicture? alpha,
        bool isPremultiplied,
        ColorDescription colors,
        LightConverter? lightConverter,
        SKColorSpace colorSpace)
    {
        if (PictureRows.Create(picture, colors) is not { } rows)
        {
            return null;
        }

        var alphaType = alpha is null
            ? SKAlphaType.Opaque
            : SKAlphaType.Premul;
        var bitmap = new SKBitmap(new SKImageInfo(picture.Width, picture.Height, SKColorType.Rgba8888, alphaType, colorSpace));
        var pixels = MemoryMarshal.Cast<byte, uint>(bitmap.GetPixelSpan());
        ConvertColors(rows, lightConverter, pixels);
        if (alpha is not null)
        {
            ApplyAlpha(alpha, isPremultiplied, pixels);
        }

        return bitmap;
    }

    private static void ConvertColors(PictureRows rows, LightConverter? lightConverter, Span<uint> pixels)
    {
        var width = rows.Width;
        var numbers = lightConverter is null
            ? []
            : new Vector4[width];
        for (var row = 0; row < rows.Height; row++)
        {
            var target = pixels.Slice(row * width, width);
            if (lightConverter is null)
            {
                rows.Read(row, target);
            }
            else
            {
                rows.Read(row, numbers);
                lightConverter.ConvertRow(row, numbers, target);
            }
        }
    }

    private static void ApplyAlpha(YuvPicture alpha, bool isPremultiplied, Span<uint> pixels)
    {
        var opacities = CreateOpacities(alpha);
        var samples = new ushort[alpha.Width];
        for (var row = 0; row < alpha.Height; row++)
        {
            alpha.CopyRow(0, row, samples);
            ApplyOpacities(samples, opacities, isPremultiplied, MemoryMarshal.AsBytes(pixels.Slice(row * alpha.Width, alpha.Width)));
        }
    }

    // The opacity for each number in the plane
    private static byte[] CreateOpacities(YuvPicture alpha)
    {
        const float LimitedStart = 16;
        const float LimitedLength = 219;
        var opacities = new byte[1 << alpha.Depth];
        float scale = 1 << (alpha.Depth - ByteBits);
        var start = alpha.Colors.IsFullRange
            ? 0
            : LimitedStart * scale;
        var length = alpha.Colors.IsFullRange
            ? opacities.Length - 1
            : LimitedLength * scale;
        for (var i = 0; i < opacities.Length; i++)
        {
            opacities[i] = (byte)Math.Clamp(MathF.Round((i - start) / length * byte.MaxValue), byte.MinValue, byte.MaxValue);
        }

        return opacities;
    }

    private static void ApplyOpacities(ushort[] samples, byte[] opacities, bool isPremultiplied, Span<byte> pixels)
    {
        const int OpacityPlace = 3;
        for (var i = 0; i < samples.Length; i++)
        {
            var opacity = opacities[samples[i]];
            var pixel = pixels.Slice(i * sizeof(uint), sizeof(uint));
            for (var channel = 0; channel < OpacityPlace; channel++)
            {
                pixel[channel] = isPremultiplied
                    ? Math.Min(pixel[channel], opacity)
                    : Multiply(pixel[channel], opacity);
            }

            pixel[OpacityPlace] = opacity;
        }
    }

    private static byte Multiply(byte value, byte opacity)
    {
        return (byte)(((value * opacity) + (byte.MaxValue / 2)) / byte.MaxValue);
    }
}
