// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;

namespace HyperText.Css.Colors;

// The properties of the color spaces.
internal static class CssColorSpaces
{
    public const int ChannelCount = 3;

    private static readonly ImmutableArray<CssValueKeyword> RgbChannels = [CssValueKeyword.R, CssValueKeyword.G, CssValueKeyword.B];
    private static readonly ImmutableArray<CssValueKeyword> XyzChannels = [CssValueKeyword.X, CssValueKeyword.Y, CssValueKeyword.Z];
    private static readonly ImmutableArray<CssValueKeyword> LabChannels = [CssValueKeyword.L, CssValueKeyword.A, CssValueKeyword.B];
    private static readonly ImmutableArray<CssValueKeyword> LchChannels = [CssValueKeyword.L, CssValueKeyword.C, CssValueKeyword.H];
    private static readonly ImmutableArray<CssValueKeyword> HslChannels = [CssValueKeyword.H, CssValueKeyword.S, CssValueKeyword.L];
    private static readonly ImmutableArray<CssValueKeyword> HwbChannels = [CssValueKeyword.H, CssValueKeyword.W, CssValueKeyword.B];

    // The channel numbers that a percentage of 100 stands for. A hue does not support percentages.
    private static readonly ImmutableArray<double> ByteScale = [255, 255, 255];
    private static readonly ImmutableArray<double> UnitScale = [1, 1, 1];
    private static readonly ImmutableArray<double> LabScale = [100, 125, 125];
    private static readonly ImmutableArray<double> OklabScale = [1, 0.4, 0.4];
    private static readonly ImmutableArray<double> LchScale = [100, 150, double.NaN];
    private static readonly ImmutableArray<double> OklchScale = [1, 0.4, double.NaN];
    private static readonly ImmutableArray<double> HueScale = [double.NaN, 100, 100];

    public static string GetName(CssColorSpace space)
    {
        return space switch
        {
            CssColorSpace.Rgb => "rgb",
            CssColorSpace.Srgb => "srgb",
            CssColorSpace.SrgbLinear => "srgb-linear",
            CssColorSpace.DisplayP3 => "display-p3",
            CssColorSpace.DisplayP3Linear => "display-p3-linear",
            CssColorSpace.A98Rgb => "a98-rgb",
            CssColorSpace.ProphotoRgb => "prophoto-rgb",
            CssColorSpace.Rec2020 => "rec2020",
            CssColorSpace.XyzD50 => "xyz-d50",
            CssColorSpace.XyzD65 => "xyz-d65",
            CssColorSpace.Lab => "lab",
            CssColorSpace.Oklab => "oklab",
            CssColorSpace.Lch => "lch",
            CssColorSpace.Oklch => "oklch",
            CssColorSpace.Hsl => "hsl",
            CssColorSpace.Hwb => "hwb",
            _ => throw CreateError(space),
        };
    }

    public static CssColorSpace? FindFunction(CssValueKeyword name)
    {
        return name switch
        {
            CssValueKeyword.Rgb or CssValueKeyword.Rgba => CssColorSpace.Rgb,
            CssValueKeyword.Hsl or CssValueKeyword.Hsla => CssColorSpace.Hsl,
            CssValueKeyword.Hwb => CssColorSpace.Hwb,
            CssValueKeyword.Lab => CssColorSpace.Lab,
            CssValueKeyword.Oklab => CssColorSpace.Oklab,
            CssValueKeyword.Lch => CssColorSpace.Lch,
            CssValueKeyword.Oklch => CssColorSpace.Oklch,
            _ => default(CssColorSpace?),
        };
    }

    // Finds the space for the first argument of the function "color()".
    public static CssColorSpace? FindPredefined(CssValueKeyword name)
    {
        return name switch
        {
            CssValueKeyword.Srgb => CssColorSpace.Srgb,
            CssValueKeyword.SrgbLinear => CssColorSpace.SrgbLinear,
            CssValueKeyword.DisplayP3 => CssColorSpace.DisplayP3,
            CssValueKeyword.DisplayP3Linear => CssColorSpace.DisplayP3Linear,
            CssValueKeyword.A98Rgb => CssColorSpace.A98Rgb,
            CssValueKeyword.ProphotoRgb => CssColorSpace.ProphotoRgb,
            CssValueKeyword.Rec2020 => CssColorSpace.Rec2020,
            CssValueKeyword.XyzD50 => CssColorSpace.XyzD50,
            CssValueKeyword.Xyz or CssValueKeyword.XyzD65 => CssColorSpace.XyzD65,
            _ => default(CssColorSpace?),
        };
    }

    public static bool IsPredefined(CssColorSpace space)
    {
        return space is >= CssColorSpace.Srgb and <= CssColorSpace.XyzD65;
    }

    // Whether the text of a color in this space usually looks like "rgb(255, 0, 0)".
    public static bool IsLegacy(CssColorSpace space)
    {
        return space is CssColorSpace.Rgb or CssColorSpace.Hsl or CssColorSpace.Hwb;
    }

    public static bool StartsWithLightness(CssColorSpace space)
    {
        return space is CssColorSpace.Lab or CssColorSpace.Oklab or CssColorSpace.Lch or CssColorSpace.Oklch;
    }

    public static bool HasChroma(CssColorSpace space)
    {
        return space is CssColorSpace.Lch or CssColorSpace.Oklch;
    }

    // The part that is an angle. The result is "None" for most spaces.
    public static CssColorParts GetHuePart(CssColorSpace space)
    {
        return space switch
        {
            CssColorSpace.Hsl or CssColorSpace.Hwb => CssColorParts.First,
            CssColorSpace.Lch or CssColorSpace.Oklch => CssColorParts.Third,
            CssColorSpace.Rgb or
            CssColorSpace.Srgb or
            CssColorSpace.SrgbLinear or
            CssColorSpace.DisplayP3 or
            CssColorSpace.DisplayP3Linear or
            CssColorSpace.A98Rgb or
            CssColorSpace.ProphotoRgb or
            CssColorSpace.Rec2020 or
            CssColorSpace.XyzD50 or
            CssColorSpace.XyzD65 or
            CssColorSpace.Lab or
            CssColorSpace.Oklab => CssColorParts.None,
            _ => throw new ArgumentOutOfRangeException(nameof(space), space, "The color space is not defined."),
        };
    }

    public static ImmutableArray<CssValueKeyword> GetChannels(CssColorSpace space)
    {
        return space switch
        {
            CssColorSpace.XyzD50 or CssColorSpace.XyzD65 => XyzChannels,
            CssColorSpace.Lab or CssColorSpace.Oklab => LabChannels,
            CssColorSpace.Lch or CssColorSpace.Oklch => LchChannels,
            CssColorSpace.Hsl => HslChannels,
            CssColorSpace.Hwb => HwbChannels,
            CssColorSpace.Rgb or
            CssColorSpace.Srgb or
            CssColorSpace.SrgbLinear or
            CssColorSpace.DisplayP3 or
            CssColorSpace.DisplayP3Linear or
            CssColorSpace.A98Rgb or
            CssColorSpace.ProphotoRgb or
            CssColorSpace.Rec2020 => RgbChannels,
            _ => throw new ArgumentOutOfRangeException(nameof(space), space, "The color space is not defined."),
        };
    }

    public static ImmutableArray<double> GetScale(CssColorSpace space)
    {
        return space switch
        {
            CssColorSpace.Rgb => ByteScale,
            CssColorSpace.Lab => LabScale,
            CssColorSpace.Oklab => OklabScale,
            CssColorSpace.Lch => LchScale,
            CssColorSpace.Oklch => OklchScale,
            CssColorSpace.Hsl or CssColorSpace.Hwb => HueScale,
            CssColorSpace.Srgb or
            CssColorSpace.SrgbLinear or
            CssColorSpace.DisplayP3 or
            CssColorSpace.DisplayP3Linear or
            CssColorSpace.A98Rgb or
            CssColorSpace.ProphotoRgb or
            CssColorSpace.Rec2020 or
            CssColorSpace.XyzD50 or
            CssColorSpace.XyzD65 => UnitScale,
            _ => throw new ArgumentOutOfRangeException(nameof(space), space, "The color space is not defined."),
        };
    }

    public static ArgumentOutOfRangeException CreateError(CssColorSpace space)
    {
        return new ArgumentOutOfRangeException(nameof(space), space, "The color space is not defined.");
    }
}
