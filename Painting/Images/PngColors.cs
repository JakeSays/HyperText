// Copyright 2024 Google LLC.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Buffers.Binary;
using HyperText.Layout.Images;
using SkiaSharp;

namespace HyperText.Painting.Images;

// Decides whether the pixels of a PNG file need a conversion to the colors of the screen.
internal static class PngColors
{
    private const int NumberSize = sizeof(uint);

    // The format for reading the pixels. If the color space is missing, Skia does not change the
    // colors.
    public static SKImageInfo FindFormat(ReadOnlySpan<byte> file, SKImageInfo format)
    {
        return HasUsualGammaOnly(file)
            ? format.WithColorSpace(null)
            : format;
    }

    // Many programs store the usual gamma value and nothing else about the colors. Chrome does not
    // change the pixels of such a file, because rounding would change some of them a little.
    private static bool HasUsualGammaOnly(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith(PngFormat.Signature))
        {
            return false;
        }

        var hasUsualGamma = false;
        var rest = file[PngFormat.Signature.Length..];
        while (rest.Length >= 2 * NumberSize)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(rest);
            var data = rest[(2 * NumberSize)..];
            switch ((PngChunkType)BinaryPrimitives.ReadUInt32BigEndian(rest[NumberSize..]))
            {
                case PngChunkType.Primaries:
                case PngChunkType.Profile:
                case PngChunkType.ColorCode:
                case PngChunkType.StandardColors:
                    return false;
                case PngChunkType.Gamma:
                    hasUsualGamma = data.Length >= NumberSize && IsUsualGamma(BinaryPrimitives.ReadUInt32BigEndian(data));
                    break;
                case PngChunkType.ImageData:
                    return hasUsualGamma;
            }

            if (length + NumberSize > (uint)data.Length)
            {
                return false;
            }

            rest = data[((int)length + NumberSize)..];
        }

        return false;
    }

    private static bool IsUsualGamma(uint number)
    {
        const float PartsPerUnit = 100_000;
        const float ScreenGamma = 2.2f;
        const float Tolerance = 0.05f;
        return MathF.Abs((number / PartsPerUnit * ScreenGamma) - 1) < Tolerance;
    }
}
