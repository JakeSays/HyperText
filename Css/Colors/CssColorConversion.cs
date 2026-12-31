// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace HyperText.Css.Colors;

// Converts the channels of colors. Most conversions go through the space XYZ with the white "D50".
// The precision and the order of the operations are those of Chromium, so that the rounded results
// are the same.
internal static class CssColorConversion
{
    private const float FullTurn = 360;
    private const float HalfTurn = 180;
    private const float SextantDegrees = 60;
    private const float ByteMaximum = 255;
    private const float LabOffset = 16f / 116f;
    private const float LabLimit = 24f / 116f;
    private const float LabSlope = 841f / 108f;

    private static readonly Vector3 LabWhite = new(0.9642f, 1, 0.8251f);
    private static readonly Vector2 WhiteD50 = new(0.34567f, 0.35850f);
    private static readonly Vector2 WhiteD65 = new(0.3127f, 0.3290f);

    private static readonly CssColorMatrix D65Matrix = CssColorMatrix.CreateAdaptation(WhiteD65);
    private static readonly CssColorMatrix InverseD65Matrix = D65Matrix.Invert();

    // The numbers are multiples of 1/65536, because the ICC profile format has that precision.
    private static readonly CssColorMatrix SrgbMatrix = new(
        new Vector3(0x6FA2, 0x6299, 0x24A0) / 0x10000,
        new Vector3(0x38F5, 0xB785, 0x0F84) / 0x10000,
        new Vector3(0x0390, 0x18DA, 0xB6CF) / 0x10000);

    private static readonly CssColorMatrix InverseSrgbMatrix = SrgbMatrix.Invert();

    private static readonly CssColorMatrix DisplayP3Matrix = new(
        new Vector3(0.515102f, 0.291965f, 0.157153f),
        new Vector3(0.241182f, 0.692236f, 0.0665819f),
        new Vector3(-0.00104941f, 0.0418818f, 0.784378f));

    private static readonly CssColorMatrix InverseDisplayP3Matrix = DisplayP3Matrix.Invert();

    private static readonly CssColorMatrix A98Matrix = new(
        new Vector3(0x9C18, 0x348D, 0x2631) / 0x10000,
        new Vector3(0x4FA5, 0xA02C, 0x102F) / 0x10000,
        new Vector3(0x04FC, 0x0F95, 0xBE9C) / 0x10000);

    private static readonly CssColorMatrix InverseA98Matrix = A98Matrix.Invert();

    private static readonly CssColorMatrix ProphotoMatrix = CssColorMatrix.CreateFromPrimaries(
        new Vector2(0.7347f, 0.2653f),
        new Vector2(0.1596f, 0.8404f),
        new Vector2(0.0366f, 0.0001f),
        WhiteD50);

    private static readonly CssColorMatrix InverseProphotoMatrix = ProphotoMatrix.Invert();

    private static readonly CssColorMatrix Rec2020Matrix = new(
        new Vector3(0.673459f, 0.165661f, 0.125100f),
        new Vector3(0.279033f, 0.675338f, 0.0456288f),
        new Vector3(-0.00193139f, 0.0299794f, 0.797162f));

    private static readonly CssColorMatrix InverseRec2020Matrix = Rec2020Matrix.Invert();

    // The definition of Oklab uses the reactions of the three kinds of cones in the eye.
    private static readonly CssColorMatrix XyzToConesMatrix = new(
        new Vector3(0.8190224432164319f, 0.3619062562801221f, -0.12887378261216414f),
        new Vector3(0.0329836671980271f, 0.9292868468965546f, 0.03614466816999844f),
        new Vector3(0.048177199566046255f, 0.26423952494422764f, 0.6335478258136937f));

    private static readonly CssColorMatrix ConesToXyzMatrix = XyzToConesMatrix.Invert();

    private static readonly CssColorMatrix OklabToConesMatrix = new(
        new Vector3(0.99999999845051981432f, 0.39633779217376785678f, 0.21580375806075880339f),
        new Vector3(1.0000000088817607767f, -0.1055613423236563494f, -0.063854174771705903402f),
        new Vector3(1.0000000546724109177f, -0.089484182094965759684f, -1.2914855378640917399f));

    private static readonly CssColorMatrix ConesToOklabMatrix = OklabToConesMatrix.Invert();

    private static readonly CssTransferFunction SrgbFunction =
        new(2.4f, (float)(1 / 1.055), (float)(0.055 / 1.055), (float)(1 / 12.92), 0.04045f);

    private static readonly CssTransferFunction InverseSrgbFunction = SrgbFunction.Invert();
    private static readonly CssTransferFunction A98Function = new(2.2f);
    private static readonly CssTransferFunction InverseA98Function = A98Function.Invert();
    private static readonly CssTransferFunction ProphotoFunction = new(1.8f);
    private static readonly CssTransferFunction InverseProphotoFunction = ProphotoFunction.Invert();
    private static readonly CssTransferFunction Rec2020Function = new(2.22222f, 0.909672f, 0.0903276f, 0.222222f, 0.0812429f);
    private static readonly CssTransferFunction InverseRec2020Function = Rec2020Function.Invert();

    // Converts between any two spaces.
    public static Vector3 Convert(CssColorSpace source, CssColorSpace target, Vector3 channels)
    {
        if (source == target)
        {
            return channels;
        }

        return target switch
        {
            CssColorSpace.Srgb => ConvertToSrgb(source, channels),
            CssColorSpace.Rgb => ConvertToSrgb(source, channels) * ByteMaximum,
            CssColorSpace.Hsl => ConvertSrgbToHsl(ConvertToSrgb(source, channels)),
            CssColorSpace.Hwb => ConvertSrgbToHwb(ConvertToSrgb(source, channels)),
            CssColorSpace.Lab when source is CssColorSpace.Lch => ConvertPolarToLab(channels),
            CssColorSpace.Oklab when source is CssColorSpace.Oklch => ConvertPolarToLab(channels),
            CssColorSpace.Lch when source is CssColorSpace.Lab => ConvertLabToPolar(channels),
            CssColorSpace.Oklch when source is CssColorSpace.Oklab => ConvertLabToPolar(channels),
            CssColorSpace.SrgbLinear or
            CssColorSpace.DisplayP3 or
            CssColorSpace.DisplayP3Linear or
            CssColorSpace.A98Rgb or
            CssColorSpace.ProphotoRgb or
            CssColorSpace.Rec2020 or
            CssColorSpace.XyzD50 or
            CssColorSpace.XyzD65 or
            CssColorSpace.Lab or
            CssColorSpace.Oklab or
            CssColorSpace.Lch or
            CssColorSpace.Oklch => ConvertFromXyz(target, ConvertToXyz(source, channels)),
            _ => throw new ArgumentOutOfRangeException(nameof(target), target, "The color space is not defined."),
        };
    }

    // Turns any angle into one between 0 and 360 degrees.
    public static float NormalizeHue(float degrees)
    {
        return ((degrees % FullTurn) + FullTurn) % FullTurn;
    }

    private static Vector3 ConvertToSrgb(CssColorSpace source, Vector3 channels)
    {
        return source switch
        {
            CssColorSpace.Srgb => channels,
            CssColorSpace.Rgb => channels / ByteMaximum,
            CssColorSpace.SrgbLinear => InverseSrgbFunction.Apply(channels),
            CssColorSpace.Hsl => ConvertHslToSrgb(channels),
            CssColorSpace.Hwb => ConvertHwbToSrgb(channels),
            CssColorSpace.DisplayP3 or
            CssColorSpace.DisplayP3Linear or
            CssColorSpace.A98Rgb or
            CssColorSpace.ProphotoRgb or
            CssColorSpace.Rec2020 or
            CssColorSpace.XyzD50 or
            CssColorSpace.XyzD65 or
            CssColorSpace.Lab or
            CssColorSpace.Oklab or
            CssColorSpace.Lch or
            CssColorSpace.Oklch => InverseSrgbFunction.Apply(InverseSrgbMatrix.Apply(ConvertToXyz(source, channels))),
            _ => throw new ArgumentOutOfRangeException(nameof(source), source, "The color space is not defined."),
        };
    }

    private static Vector3 ConvertToXyz(CssColorSpace source, Vector3 channels)
    {
        return source switch
        {
            CssColorSpace.Rgb or
            CssColorSpace.Srgb or
            CssColorSpace.Hsl or
            CssColorSpace.Hwb => SrgbMatrix.Apply(SrgbFunction.Apply(ConvertToSrgb(source, channels))),
            CssColorSpace.SrgbLinear => SrgbMatrix.Apply(channels),
            CssColorSpace.DisplayP3 => DisplayP3Matrix.Apply(SrgbFunction.Apply(channels)),
            CssColorSpace.DisplayP3Linear => DisplayP3Matrix.Apply(channels),
            CssColorSpace.A98Rgb => A98Matrix.Apply(A98Function.Apply(channels)),
            CssColorSpace.ProphotoRgb => ProphotoMatrix.Apply(ProphotoFunction.Apply(channels)),
            CssColorSpace.Rec2020 => Rec2020Matrix.Apply(Rec2020Function.Apply(channels)),
            CssColorSpace.XyzD50 => channels,
            CssColorSpace.XyzD65 => D65Matrix.Apply(channels),
            CssColorSpace.Lab => ConvertLabToXyz(channels),
            CssColorSpace.Lch => ConvertLabToXyz(ConvertPolarToLab(channels)),
            CssColorSpace.Oklab => ConvertOklabToXyz(channels),
            CssColorSpace.Oklch => ConvertOklabToXyz(ConvertPolarToLab(channels)),
            _ => throw CssColorSpaces.CreateError(source),
        };
    }

    private static Vector3 ConvertFromXyz(CssColorSpace target, Vector3 channels)
    {
        return target switch
        {
            CssColorSpace.SrgbLinear => InverseSrgbMatrix.Apply(channels),
            CssColorSpace.DisplayP3 => InverseSrgbFunction.Apply(InverseDisplayP3Matrix.Apply(channels)),
            CssColorSpace.DisplayP3Linear => InverseDisplayP3Matrix.Apply(channels),
            CssColorSpace.A98Rgb => InverseA98Function.Apply(InverseA98Matrix.Apply(channels)),
            CssColorSpace.ProphotoRgb => InverseProphotoFunction.Apply(InverseProphotoMatrix.Apply(channels)),
            CssColorSpace.Rec2020 => InverseRec2020Function.Apply(InverseRec2020Matrix.Apply(channels)),
            CssColorSpace.XyzD50 => channels,
            CssColorSpace.XyzD65 => InverseD65Matrix.Apply(channels),
            CssColorSpace.Lab => ConvertXyzToLab(channels),
            CssColorSpace.Lch => ConvertLabToPolar(ConvertXyzToLab(channels)),
            CssColorSpace.Oklab => ConvertXyzToOklab(channels),
            CssColorSpace.Oklch => ConvertLabToPolar(ConvertXyzToOklab(channels)),
            CssColorSpace.Rgb or
            CssColorSpace.Srgb or
            CssColorSpace.Hsl or
            CssColorSpace.Hwb => throw new ArgumentException("The conversion does not go through XYZ.", nameof(target)),
            _ => throw CssColorSpaces.CreateError(target),
        };
    }

    private static Vector3 ConvertLabToXyz(Vector3 lab)
    {
        var y = (lab.X + 16) / 116;
        var x = y + (lab.Y / 500);
        var z = y - (lab.Z / 200);
        return new Vector3(Invert(x), Invert(y), Invert(z)) * LabWhite;

        static float Invert(float value)
        {
            return value <= LabLimit
                ? 108f / 841f * (value - LabOffset)
                : value * value * value;
        }
    }

    private static Vector3 ConvertXyzToLab(Vector3 xyz)
    {
        var relative = xyz / LabWhite;
        var x = Apply(relative.X);
        var y = Apply(relative.Y);
        var z = Apply(relative.Z);
        return new Vector3((116 * y) - 16, 500 * (x - y), 200 * (y - z));

        static float Apply(float value)
        {
            return value <= LabLimit * LabLimit * LabLimit
                ? (LabSlope * value) + LabOffset
                : float.Pow(value, 1f / 3f);
        }
    }

    private static Vector3 ConvertOklabToXyz(Vector3 oklab)
    {
        var cones = OklabToConesMatrix.Apply(oklab);
        return D65Matrix.Apply(ConesToXyzMatrix.Apply(cones * cones * cones));
    }

    private static Vector3 ConvertXyzToOklab(Vector3 xyz)
    {
        var cones = XyzToConesMatrix.Apply(InverseD65Matrix.Apply(xyz));
        var roots = new Vector3(FindCubeRoot(cones.X), FindCubeRoot(cones.Y), FindCubeRoot(cones.Z));
        return ConesToOklabMatrix.Apply(roots);
    }

    private static float FindCubeRoot(float value)
    {
        return value < 0
            ? -float.Pow(-value, 1f / 3f)
            : float.Pow(value, 1f / 3f);
    }

    // The lightness stays the same. The two others become a distance and an angle.
    private static Vector3 ConvertLabToPolar(Vector3 lab)
    {
        var chroma = float.Sqrt((lab.Y * lab.Y) + (lab.Z * lab.Z));
        var hue = float.RadiansToDegrees(float.Atan2(lab.Z, lab.Y));
        return new Vector3(lab.X, chroma, hue);
    }

    private static Vector3 ConvertPolarToLab(Vector3 polar)
    {
        var hue = float.DegreesToRadians(polar.Z);
        return new Vector3(polar.X, polar.Y * float.Cos(hue), polar.Y * float.Sin(hue));
    }

    private static Vector3 ConvertHslToSrgb(Vector3 hsl)
    {
        var hue = hsl.X;
        var saturation = hsl.Y;
        var lightness = hsl.Z;
        return saturation == 0
            ? new Vector3(lightness)
            : new Vector3(Compute(0), Compute(8), Compute(4));

        float Compute(float offset)
        {
            var position = (offset + (hue / 30)) % 12;
            var amount = saturation * float.Min(lightness, 1 - lightness);
            return lightness - (amount * float.Max(-1, float.Min(float.Min(position - 3, 9 - position), 1)));
        }
    }

    private static Vector3 ConvertSrgbToHsl(Vector3 rgb)
    {
        var minimum = float.Min(float.Min(rgb.X, rgb.Y), rgb.Z);
        var maximum = float.Max(float.Max(rgb.X, rgb.Y), rgb.Z);
        var lightness = minimum + ((maximum - minimum) / 2);
        var saturation = maximum == minimum || lightness is 0 or 1
            ? 0
            : (maximum - lightness) / float.Min(lightness, 1 - lightness);
        var hue = FindHue(rgb, minimum, maximum);

        // Colors beyond the range of every screen can have a negative saturation. The opposite hue
        // makes it positive.
        if (saturation < 0)
        {
            hue += HalfTurn;
            saturation = -saturation;
        }

        return new Vector3(LimitHue(hue), saturation, lightness);
    }

    private static Vector3 ConvertHwbToSrgb(Vector3 hwb)
    {
        var white = hwb.Y;
        var black = hwb.Z;
        if (white + black >= 1)
        {
            return new Vector3(white / (white + black));
        }

        var pureColor = ConvertHslToSrgb(new Vector3(hwb.X, 1, 0.5f));
        return pureColor + (new Vector3(white) - ((white + black) * pureColor));
    }

    private static Vector3 ConvertSrgbToHwb(Vector3 rgb)
    {
        var minimum = float.Min(float.Min(rgb.X, rgb.Y), rgb.Z);
        var maximum = float.Max(float.Max(rgb.X, rgb.Y), rgb.Z);
        var hue = LimitHue(FindHue(rgb, minimum, maximum));
        return new Vector3(hue, minimum, 1 - maximum);
    }

    private static float FindHue(Vector3 rgb, float minimum, float maximum)
    {
        var range = maximum - minimum;
        if (range == 0)
        {
            return 0;
        }

        if (maximum == rgb.X)
        {
            var turn = rgb.Y < rgb.Z
                ? 6
                : 0;
            return (((rgb.Y - rgb.Z) / range) + turn) * SextantDegrees;
        }

        return maximum == rgb.Y
            ? (((rgb.Z - rgb.X) / range) + 2) * SextantDegrees
            : (((rgb.X - rgb.Y) / range) + 4) * SextantDegrees;
    }

    private static float LimitHue(float hue)
    {
        return hue >= FullTurn
            ? hue - FullTurn
            : hue;
    }
}
