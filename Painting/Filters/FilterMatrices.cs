// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;

namespace HyperText.Painting.Filters;

// The matrices of the functions that change colors. The numbers are those of the standard "Filter
// Effects".
internal static class FilterMatrices
{
    // Only the opacity remains, and all colors become black.
    public static readonly ImmutableArray<float> Alpha = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0];

    public static readonly ImmutableArray<float> LuminanceToAlpha = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.2125f, 0.7154f, 0.0721f, 0, 0];

    public static readonly ImmutableArray<float> Identity = CreateScale(1, 0);

    public static ImmutableArray<float> CreateBrightness(float amount)
    {
        return CreateScale(amount, 0);
    }

    public static ImmutableArray<float> CreateContrast(float amount)
    {
        const float Middle = 0.5f;
        return CreateScale(amount, Middle - (Middle * amount));
    }

    public static ImmutableArray<float> CreateInversion(float amount)
    {
        return CreateScale(1 - (2 * amount), amount);
    }

    public static ImmutableArray<float> CreateOpacity(float amount)
    {
        return [1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, amount, 0];
    }

    // The colors do not change if the amount is 1.
    public static ImmutableArray<float> CreateSaturation(float amount)
    {
        const float Red = 0.213f;
        const float Green = 0.715f;
        return CreateSaturation(Red, Green, amount);
    }

    public static ImmutableArray<float> CreateGrayscale(float amount)
    {
        const float Red = 0.2126f;
        const float Green = 0.7152f;
        return CreateSaturation(Red, Green, 1 - amount);
    }

    public static ImmutableArray<float> CreateSepia(float amount)
    {
        var rest = 1 - amount;
        return
        [
            0.393f + (0.607f * rest), 0.769f - (0.769f * rest), 0.189f - (0.189f * rest), 0, 0,
            0.349f - (0.349f * rest), 0.686f + (0.314f * rest), 0.168f - (0.168f * rest), 0, 0,
            0.272f - (0.272f * rest), 0.534f - (0.534f * rest), 0.131f + (0.869f * rest), 0, 0,
            0, 0, 0, 1, 0,
        ];
    }

    // The angle is in degrees.
    public static ImmutableArray<float> CreateHueRotation(float angle)
    {
        var (sine, cosine) = MathF.SinCos(float.DegreesToRadians(angle));
        return
        [
            0.213f + (cosine * 0.787f) - (sine * 0.213f),
            0.715f - (cosine * 0.715f) - (sine * 0.715f),
            0.072f - (cosine * 0.072f) + (sine * 0.928f),
            0,
            0,
            0.213f - (cosine * 0.213f) + (sine * 0.143f),
            0.715f + (cosine * 0.285f) + (sine * 0.140f),
            0.072f - (cosine * 0.072f) - (sine * 0.283f),
            0,
            0,
            0.213f - (cosine * 0.213f) - (sine * 0.787f),
            0.715f - (cosine * 0.715f) + (sine * 0.715f),
            0.072f + (cosine * 0.928f) + (sine * 0.072f),
            0,
            0,
            0, 0, 0, 1, 0,
        ];
    }

    private static ImmutableArray<float> CreateScale(float factor, float offset)
    {
        return [factor, 0, 0, 0, offset, 0, factor, 0, 0, offset, 0, 0, factor, 0, offset, 0, 0, 0, 1, 0];
    }

    // The two numbers are the brightness of red and green. That of blue is the rest, so that white
    // always stays white.
    private static ImmutableArray<float> CreateSaturation(float red, float green, float amount)
    {
        var otherRed = red - (red * amount);
        var otherGreen = green - (green * amount);
        var ownRed = red + ((1 - red) * amount);
        var ownGreen = green + ((1 - green) * amount);
        return
        [
            ownRed, otherGreen, 1 - (ownRed + otherGreen), 0, 0,
            otherRed, ownGreen, 1 - (otherRed + ownGreen), 0, 0,
            otherRed, otherGreen, 1 - (otherRed + otherGreen), 0, 0,
            0, 0, 0, 1, 0,
        ];
    }
}
