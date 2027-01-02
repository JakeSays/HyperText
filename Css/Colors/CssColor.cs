// Copyright 2003-2006 Apple Computer, Inc.
// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Colors;

// A color in any color space. Missing parts have the number zero.
internal readonly struct CssColor : IEquatable<CssColor>
{
    private const float ByteMaximum = 255;
    private const float MaximumLabLightness = 100;
    private const float HalfTurn = 180;
    private const float FullTurn = 360;
    private const int BitsPerByte = 8;
    private const int BitsPerDigit = 4;

    // Below this chroma, a color is gray and does not have a hue. The chroma of white can be 0.0188
    // because of rounding.
    private const float MaximumGrayChroma = 0.02f;

    // Prevents that a channel of exactly 127.5 is rounded down.
    private const float RoundingTolerance = 1e-07f;

    private const int ShortAlphaDigitCount = 2;
    private const int LongAlphaDigitCount = 3;

    public CssColorSpace Space { get; }

    public CssColorParts MissingParts { get; }

    public Vector3 Channels { get; }

    // From 0 for transparent colors to 1 for opaque ones.
    public float Alpha { get; }

    public bool IsOpaque => Alpha >= 1;

    // Whether the text of the color looks like "rgb(255, 0, 0)", as it did before there were other
    // color spaces.
    public bool IsLegacy => CssColorSpaces.IsLegacy(Space) && MissingParts is CssColorParts.None;

    private CssColor(CssColorSpace space, CssColorParts missingParts, Vector3 channels, float alpha)
    {
        Space = space;
        MissingParts = missingParts;
        Channels = channels;
        Alpha = alpha;
    }

    // A part is missing if it is null.
    public static CssColor Create(CssColorSpace space, double? first, double? second, double? third, double? alpha)
    {
        var missingParts = CssColorParts.None;
        var channels = new Vector3(
            GetNumber(first, CssColorParts.First),
            GetNumber(second, CssColorParts.Second),
            GetNumber(third, CssColorParts.Third));
        var limitedAlpha = float.Clamp(GetNumber(alpha, CssColorParts.Alpha), 0, 1);
        if (CssColorSpaces.StartsWithLightness(space) && !float.IsNaN(channels.X))
        {
            var maximum = space is CssColorSpace.Lab or CssColorSpace.Lch
                ? MaximumLabLightness
                : 1;
            channels.X = float.Clamp(channels.X, 0, maximum);
        }

        if (CssColorSpaces.HasChroma(space))
        {
            channels.Y = float.Max(channels.Y, 0);
        }

        return new CssColor(space, missingParts, channels, limitedAlpha);

        float GetNumber(double? number, CssColorParts part)
        {
            if (number is null)
            {
                missingParts |= part;
                return 0;
            }

            return (float)number.Value;
        }
    }

    // The bytes of the number are alpha, red, green and blue.
    public static CssColor CreateFromBytes(uint color)
    {
        var channels = new Vector3(
            (byte)(color >> (2 * BitsPerByte)),
            (byte)(color >> BitsPerByte),
            (byte)color);
        return new CssColor(CssColorSpace.Rgb, CssColorParts.None, channels, (byte)(color >> (3 * BitsPerByte)) / ByteMaximum);
    }

    // Finds the color for the digits that follow "#", such as "ff0000".
    public static CssColor? FindHexadecimal(ReadOnlySpan<char> digits)
    {
        if (digits.Length is not (3 or 4 or 6 or 8)
            || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var number))
        {
            return null;
        }

        if (digits.Length is 3 or 4)
        {
            number = RepeatDigits(number, digits.Length);
        }

        // The last two digits are alpha, but the number has it at the start.
        var color = digits.Length is 4 or 8
            ? uint.RotateRight(number, BitsPerByte)
            : number | 0xFF000000;
        return CreateFromBytes(color);
    }

    // Converts the color. Missing parts count as zero, except for the case that a gray color does
    // not have a hue.
    public CssColor ConvertTo(CssColorSpace space)
    {
        if (space == Space)
        {
            return this;
        }

        var channels = CssColorConversion.Convert(Space, space, Channels);
        var missingParts = MissingParts & CssColorParts.Alpha;
        if (CssColorSpaces.HasChroma(space))
        {
            if (!(space is CssColorSpace.Oklch && Space is CssColorSpace.Oklab))
            {
                channels.Z = CssColorConversion.NormalizeHue(channels.Z);
            }

            if (channels.Y <= MaximumGrayChroma)
            {
                missingParts |= CssColorParts.Third;
            }
        }
        else if ((space is CssColorSpace.Hsl && channels.Y == 0) || (space is CssColorSpace.Hwb && channels.Y + channels.Z >= 1))
        {
            missingParts |= CssColorParts.First;
        }

        return new CssColor(space, missingParts, channels, Alpha);
    }

    // The channels for a screen, usually from 0 to 1. Other numbers stand for colors that this
    // space does not contain.
    public Vector3 ToSrgb()
    {
        return CssColorConversion.Convert(Space, CssColorSpace.Srgb, Channels);
    }

    // The color between two others. A missing part is the same as in the other color.
    public static CssColor Interpolate(CssColorInterpolation method, CssColor first, CssColor second, float position)
    {
        var start = first.ConvertForInterpolation(method.Space);
        var end = second.ConvertForInterpolation(method.Space);
        var missingParts = start.MissingParts & end.MissingParts;
        var completeStart = start.FillFrom(end);
        var completeEnd = end.FillFrom(start);
        var startChannels = completeStart.Premultiply();
        var endChannels = completeEnd.Premultiply();
        var channels = Vector3.Lerp(startChannels, endChannels, position);
        channels = method.Space switch
        {
            CssColorSpace.Hsl or CssColorSpace.Hwb =>
                channels with { X = InterpolateHue(startChannels.X, endChannels.X, position, method.Hue) },
            CssColorSpace.Lch or CssColorSpace.Oklch =>
                channels with { Z = InterpolateHue(startChannels.Z, endChannels.Z, position, method.Hue) },
            _ => channels,
        };

        // The interpolation of two equal numbers can be a little smaller than both, and the color
        // would not be opaque anymore.
        var alpha = completeStart.Alpha == completeEnd.Alpha
            ? completeStart.Alpha
            : float.Lerp(completeStart.Alpha, completeEnd.Alpha, position);
        var result = Create(
            method.Space,
            GetPart(channels.X, CssColorParts.First),
            GetPart(channels.Y, CssColorParts.Second),
            GetPart(channels.Z, CssColorParts.Third),
            GetPart(alpha, CssColorParts.Alpha));
        return result.RemovePremultiplication();

        double? GetPart(float number, CssColorParts part)
        {
            return missingParts.HasFlag(part)
                ? null
                : number;
        }
    }

    // The color beside another one in a gradient, which replaces the missing parts. The result is
    // null if nothing is missing.
    public CssColor? Complete(CssColor neighbor, CssColorSpace space)
    {
        var converted = ConvertForInterpolation(space);
        return converted.MissingParts is CssColorParts.None
            ? null
            : converted.FillFrom(neighbor.ConvertForInterpolation(space));
    }

    public CssColor MultiplyAlpha(float factor)
    {
        return new CssColor(Space, MissingParts, Channels, Alpha * factor);
    }

    public bool Equals(CssColor other)
    {
        return Space == other.Space
            && MissingParts == other.MissingParts
            && Channels == other.Channels
            && Alpha == other.Alpha;
    }

    public override bool Equals(object? obj)
    {
        return obj is CssColor other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Space, MissingParts, Channels, Alpha);
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }

    public void AppendTo(StringBuilder output)
    {
        if (IsLegacy)
        {
            AppendLegacy(output);
            return;
        }

        if (Space is CssColorSpace.Rgb)
        {
            var color = new CssColor(CssColorSpace.Srgb, MissingParts, ToSrgb(), Alpha);
            color.AppendChannels(output);
            return;
        }

        AppendChannels(output);
    }

    public static bool operator ==(CssColor left, CssColor right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(CssColor left, CssColor right)
    {
        return !left.Equals(right);
    }

    // Turns "abc" into "aabbcc".
    private static uint RepeatDigits(uint number, int count)
    {
        var result = 0U;
        for (var i = count; i > 0; i--)
        {
            var digit = (number >> ((i - 1) * BitsPerDigit)) & 0xF;
            result = (result << BitsPerByte) | (digit * 0x11);
        }

        return result;
    }

    private static float InterpolateHue(float start, float end, float position, CssHueInterpolation method)
    {
        var difference = end - start;
        switch (method)
        {
            case CssHueInterpolation.Shorter:
                if (difference > HalfTurn)
                {
                    start += FullTurn;
                }
                else if (difference < -HalfTurn)
                {
                    end += FullTurn;
                }

                break;
            case CssHueInterpolation.Longer:
                if (difference is > 0 and < HalfTurn)
                {
                    start += FullTurn;
                }
                else if (difference is > -HalfTurn and <= 0)
                {
                    end += FullTurn;
                }

                break;
            case CssHueInterpolation.Increasing:
                if (difference < 0)
                {
                    end += FullTurn;
                }

                break;
            case CssHueInterpolation.Decreasing:
                if (difference > 0)
                {
                    start += FullTurn;
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(method), method, "The direction is not defined.");
        }

        return CssColorConversion.NormalizeHue(float.Lerp(start, end, position));
    }

    // A missing part stays missing if the other space has a similar one.
    private CssColor ConvertForInterpolation(CssColorSpace space)
    {
        if (space == Space)
        {
            return this;
        }

        var converted = ConvertTo(space);
        return converted.RemoveParts(FindSimilarMissingParts(space));
    }

    private CssColorParts FindSimilarMissingParts(CssColorSpace space)
    {
        var missingChannels = MissingParts & CssColorParts.Channels;
        if (missingChannels is CssColorParts.None or CssColorParts.Channels)
        {
            return missingChannels;
        }

        var isFirstMissing = MissingParts.HasFlag(CssColorParts.First);
        var isSecondMissing = MissingParts.HasFlag(CssColorParts.Second);
        var isThirdMissing = MissingParts.HasFlag(CssColorParts.Third);
        var isTargetLab = space is CssColorSpace.Lab or CssColorSpace.Oklab;
        var isTargetPolar = CssColorSpaces.HasChroma(space);
        switch (Space)
        {
            case CssColorSpace.Lab or CssColorSpace.Oklab:
                if (isTargetLab)
                {
                    return missingChannels;
                }

                var isColorMissing = isSecondMissing && isThirdMissing;
                if (isTargetPolar)
                {
                    return Combine(isFirstMissing, isColorMissing, isColorMissing);
                }

                return space is CssColorSpace.Hsl
                    ? Combine(isColorMissing, isColorMissing, isFirstMissing)
                    : CssColorParts.None;
            case CssColorSpace.Lch or CssColorSpace.Oklch:
                if (isTargetPolar)
                {
                    return missingChannels;
                }

                if (isTargetLab)
                {
                    var arePolarPartsMissing = isSecondMissing && isThirdMissing;
                    return Combine(isFirstMissing, arePolarPartsMissing, arePolarPartsMissing);
                }

                if (space is CssColorSpace.Hsl)
                {
                    return Combine(isThirdMissing, isSecondMissing, isFirstMissing);
                }

                var isShadeMissing = isFirstMissing && isSecondMissing;
                return space is CssColorSpace.Hwb
                    ? Combine(isThirdMissing, isShadeMissing, isShadeMissing)
                    : CssColorParts.None;
            case CssColorSpace.Hsl:
                if (isTargetPolar)
                {
                    return Combine(isThirdMissing, isSecondMissing, isFirstMissing);
                }

                if (isTargetLab)
                {
                    var areHuePartsMissing = isFirstMissing && isSecondMissing;
                    return Combine(isThirdMissing, areHuePartsMissing, areHuePartsMissing);
                }

                var areToneFieldsMissing = isSecondMissing && isThirdMissing;
                return space is CssColorSpace.Hwb
                    ? Combine(isFirstMissing, areToneFieldsMissing, areToneFieldsMissing)
                    : CssColorParts.None;
            case CssColorSpace.Hwb:
                var areAmountsMissing = isSecondMissing && isThirdMissing;
                if (isTargetPolar)
                {
                    return Combine(areAmountsMissing, areAmountsMissing, isFirstMissing);
                }

                return space is CssColorSpace.Hsl
                    ? Combine(isFirstMissing, areAmountsMissing, areAmountsMissing)
                    : CssColorParts.None;
            default:
                return space is CssColorSpace.Rgb || CssColorSpaces.IsPredefined(space)
                    ? missingChannels
                    : CssColorParts.None;
        }
    }

    private static CssColorParts Combine(bool hasFirst, bool hasSecond, bool hasThird)
    {
        var first = hasFirst
            ? CssColorParts.First
            : CssColorParts.None;
        var second = hasSecond
            ? CssColorParts.Second
            : CssColorParts.None;
        var third = hasThird
            ? CssColorParts.Third
            : CssColorParts.None;
        return first | second | third;
    }

    private CssColor RemoveParts(CssColorParts parts)
    {
        var channels = Channels;
        if (parts.HasFlag(CssColorParts.First))
        {
            channels.X = 0;
        }

        if (parts.HasFlag(CssColorParts.Second))
        {
            channels.Y = 0;
        }

        if (parts.HasFlag(CssColorParts.Third))
        {
            channels.Z = 0;
        }

        return new CssColor(Space, MissingParts | parts, channels, Alpha);
    }

    // Copies the parts that are missing here from a color in the same space.
    private CssColor FillFrom(CssColor other)
    {
        var parts = MissingParts & ~other.MissingParts;
        if (parts is CssColorParts.None)
        {
            return this;
        }

        var channels = Channels;
        if (parts.HasFlag(CssColorParts.First))
        {
            channels.X = other.Channels.X;
        }

        if (parts.HasFlag(CssColorParts.Second))
        {
            channels.Y = other.Channels.Y;
        }

        if (parts.HasFlag(CssColorParts.Third))
        {
            channels.Z = other.Channels.Z;
        }

        var alpha = parts.HasFlag(CssColorParts.Alpha)
            ? other.Alpha
            : Alpha;
        return new CssColor(Space, MissingParts & ~parts, channels, alpha);
    }

    // Multiplies everything except the hue with alpha, so that a transparent color has less weight
    // than an opaque one.
    private Vector3 Premultiply()
    {
        return MissingParts.HasFlag(CssColorParts.Alpha)
            ? Channels
            : Channels * GetAlphaFactors(Alpha);
    }

    private CssColor RemovePremultiplication()
    {
        return MissingParts.HasFlag(CssColorParts.Alpha) || Alpha == 0
            ? this
            : new CssColor(Space, MissingParts, Channels / GetAlphaFactors(Alpha), Alpha);
    }

    private Vector3 GetAlphaFactors(float alpha)
    {
        return CssColorSpaces.GetHuePart(Space) switch
        {
            CssColorParts.First => new Vector3(1, alpha, alpha),
            CssColorParts.Third => new Vector3(alpha, alpha, 1),
            CssColorParts.None => new Vector3(alpha),
            _ => throw new InvalidOperationException("The hue is not at a possible place."),
        };
    }

    private void AppendLegacy(StringBuilder output)
    {
        var prefix = IsOpaque
            ? "rgb("
            : "rgba(";
        output.Append(prefix);
        var channels = Channels;
        if (Space is not CssColorSpace.Rgb)
        {
            channels = (ToSrgb() + new Vector3(RoundingTolerance)) * ByteMaximum;
        }

        AppendByte(output, channels.X);
        output.Append(", ");
        AppendByte(output, channels.Y);
        output.Append(", ");
        AppendByte(output, channels.Z);
        if (!IsOpaque)
        {
            output.Append(", ");
            AppendLegacyAlpha(output);
        }

        output.Append(')');
    }

    private static void AppendByte(StringBuilder output, float channel)
    {
        var number = float.IsNaN(channel)
            ? 0
            : (int)float.Round(float.Clamp(channel, 0, ByteMaximum), MidpointRounding.AwayFromZero);
        output.Append(CultureInfo.InvariantCulture, $"{number}");
    }

    // The text has two digits if they are enough for 256 different values, or three.
    private void AppendLegacyAlpha(StringBuilder output)
    {
        var alphaByte = double.Clamp(RoundAwayFromZero((Alpha + RoundingTolerance) * ByteMaximum), 0, ByteMaximum);
        var shortAlpha = RoundAwayFromZero(alphaByte * 100 / ByteMaximum) / 100;
        if (RoundAwayFromZero(shortAlpha * ByteMaximum) == alphaByte)
        {
            CssNumberFormat.AppendRounded(output, shortAlpha, ShortAlphaDigitCount);
        }
        else
        {
            CssNumberFormat.AppendRounded(output, RoundAwayFromZero(alphaByte * 1000 / ByteMaximum) / 1000, LongAlphaDigitCount);
        }
    }

    private static double RoundAwayFromZero(double number)
    {
        return System.Math.Round(number, MidpointRounding.AwayFromZero);
    }

    private void AppendChannels(StringBuilder output)
    {
        var name = CssColorSpaces.GetName(Space);
        if (CssColorSpaces.IsPredefined(Space))
        {
            output.Append("color(").Append(name).Append(' ');
        }
        else
        {
            output.Append(name).Append('(');
        }

        var hasPercentages = Space is CssColorSpace.Hsl or CssColorSpace.Hwb;
        AppendChannel(output, Channels.X, CssColorParts.First, false);
        output.Append(' ');
        AppendChannel(output, Channels.Y, CssColorParts.Second, hasPercentages);
        output.Append(' ');
        AppendChannel(output, Channels.Z, CssColorParts.Third, hasPercentages);
        if (Alpha != 1 || MissingParts.HasFlag(CssColorParts.Alpha))
        {
            output.Append(" / ");
            AppendChannel(output, Alpha, CssColorParts.Alpha, false);
        }

        output.Append(')');
    }

    private void AppendChannel(StringBuilder output, float number, CssColorParts part, bool isPercentage)
    {
        if (MissingParts.HasFlag(part))
        {
            output.Append("none");
            return;
        }

        var unit = isPercentage
            ? CssUnit.Percentage
            : CssUnit.Number;
        var scaledNumber = isPercentage
            ? number * 100
            : number;
        if (float.IsFinite(scaledNumber))
        {
            CssNumberFormat.AppendRounded(output, scaledNumber, CssNumberFormat.UsualDigitCount);
            output.Append(CssUnits.GetText(unit));
        }
        else
        {
            output.Append("calc(");
            CssNumericValue.AppendNumber(output, scaledNumber, unit);
            output.Append(')');
        }
    }
}
