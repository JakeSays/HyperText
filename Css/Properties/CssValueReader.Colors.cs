// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Globalization;
using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Colors. A color with known numbers becomes one value here. All others stay as they are, because
// they depend on the element.
internal sealed partial class CssValueReader
{
    private const double FullTurn = 360;
    private const double ByteMaximum = 255;
    private const double FullPercentage = 100;
    private const int HexadecimalColorLength = 6;
    private const int ShortHexadecimalColorLength = 3;
    private const double MaximumQuirkyColor = 1_000_000;

    // Reads a color. In quirks mode, the character "#" can be missing.
    public CssValue? ReadColorOrQuirk()
    {
        if (ReadColor() is { } color)
        {
            return color;
        }

        return _mode is CssValueMode.Quirks
            ? ReadQuirkyColor()
            : null;
    }

    public CssValue? ReadAbsoluteColor()
    {
        return ReadColor(CssColorRestriction.Absolute);
    }

    public CssValue? ReadColor(CssColorRestriction restriction = CssColorRestriction.None)
    {
        if (PeekFunction() is { } function)
        {
            return function switch
            {
                CssValueKeyword.ColorMix => ReadColorMix(restriction),
                CssValueKeyword.Alpha => ReadAlphaColor(restriction),
                CssValueKeyword.ContrastColor => ReadContrastColor(restriction),
                CssValueKeyword.LightDark when restriction is not CssColorRestriction.Absolute => ReadLightDark(() => ReadColor(restriction)),
                CssValueKeyword.Color => ReadColorFunction(null, restriction),
                _ => CssColorSpaces.FindFunction(function) is { } space
                    ? ReadColorFunction(space, restriction)
                    : null,
            };
        }

        if (PeekKeyword() is { } keyword)
        {
            return IsPossibleColor(keyword, restriction)
                ? ReadKeyword(keyword)
                : null;
        }

        if (_stream.Peek().Kind is not CssTokenKind.Hash || CssColor.FindHexadecimal(_stream.Peek().Text.Span) is not { } color)
        {
            return null;
        }

        _stream.ReadAndSkipWhiteSpace();
        return new CssColorValue(color);
    }

    // Reads "light dark only", where unknown words are possible for later versions of CSS.
    private CssValue? ReadColorScheme()
    {
        if (ReadKeyword(CssValueKeyword.Normal) is { } normal)
        {
            return normal;
        }

        CssKeywordValue? only = null;
        var schemes = ImmutableArray.CreateBuilder<CssValue>();
        while (PeekKeyword() is not CssValueKeyword.Normal)
        {
            if (ReadKeyword(CssValueKeyword.Only) is { } word)
            {
                if (only is not null)
                {
                    return null;
                }

                only = word;
                if (schemes.Count > 0)
                {
                    break;
                }

                continue;
            }

            var scheme = (CssValue?)ReadKeyword(CssValueKeyword.Light, CssValueKeyword.Dark) ?? ReadIdentifier();
            if (scheme is null)
            {
                break;
            }

            schemes.Add(scheme);
        }

        if (schemes.Count == 0 || PeekKeyword() is CssValueKeyword.Normal)
        {
            return null;
        }

        if (only is not null)
        {
            schemes.Add(only);
        }

        return new CssListValue(CssListSeparator.Space, schemes.DrainToImmutable());
    }

    private bool IsPossibleColor(CssValueKeyword keyword, CssColorRestriction restriction)
    {
        if (keyword is CssValueKeyword.WebkitFocusRingColor && _mode is not (CssValueMode.Quirks or CssValueMode.BuiltIn))
        {
            return false;
        }

        var dependsOnTheme = keyword is CssValueKeyword.Currentcolor || CssColorKeywords.IsSystemColor(keyword);
        return CssColorKeywords.IsColor(keyword) && !(dependsOnTheme && restriction is CssColorRestriction.Absolute);
    }

    // The tokenizer reads "112233" as a number and "00ff00" as a number with a unit.
    private CssColorValue? ReadQuirkyColor()
    {
        ref readonly var token = ref _stream.Peek();
        string digits;
        if (token.Kind is CssTokenKind.Number or CssTokenKind.Dimension)
        {
            if (!token.IsInteger || token.Number is < 0 or >= MaximumQuirkyColor)
            {
                return null;
            }

            var number = ((int)token.Number).ToString(CultureInfo.InvariantCulture);
            var unit = token.Kind is CssTokenKind.Dimension
                ? token.Text.ToString()
                : "";
            digits = (number + unit).PadLeft(HexadecimalColorLength, '0');
        }
        else if (token.Kind is CssTokenKind.Identifier)
        {
            digits = token.Text.ToString();
        }
        else
        {
            return null;
        }

        if (digits.Length is not (ShortHexadecimalColorLength or HexadecimalColorLength)
            || CssColor.FindHexadecimal(digits) is not { } color)
        {
            return null;
        }

        _stream.ReadAndSkipWhiteSpace();
        return new CssColorValue(color);
    }

    // Reads a function with a value for the light and one for the dark color scheme.
    private CssLightDarkValue? ReadLightDark(Func<CssValue?> readValue)
    {
        return ReadFunction(ReadArguments);

        CssLightDarkValue? ReadArguments()
        {
            return readValue() is { } light && SkipComma() && readValue() is { } dark
                ? new CssLightDarkValue(light, dark)
                : null;
        }
    }

    private CssContrastColorValue? ReadContrastColor(CssColorRestriction restriction)
    {
        return ReadFunction(ReadArguments);

        CssContrastColorValue? ReadArguments()
        {
            return ReadColor(restriction) is { } color
                ? new CssContrastColorValue(color)
                : null;
        }
    }

    private CssAlphaColorValue? ReadAlphaColor(CssColorRestriction restriction)
    {
        return ReadFunction(ReadArguments);

        CssAlphaColorValue? ReadArguments()
        {
            if (!SkipKeyword(CssValueKeyword.From) || ReadColor(restriction) is not { } origin || !SkipSlash())
            {
                return null;
            }

            var channels = new CssColorChannels([CssValueKeyword.Alpha], []);
            return ReadColorPart(channels, false, restriction) is { } alpha
                ? new CssAlphaColorValue(origin, alpha)
                : null;
        }
    }

    private CssColorMixValue? ReadColorMix(CssColorRestriction restriction)
    {
        return ReadFunction(ReadArguments);

        CssColorMixValue? ReadArguments()
        {
            if (!ReadColorInterpolation(out var interpolation) || (interpolation is not null && !SkipComma()))
            {
                return null;
            }

            if (ReadMixedColor(restriction, out var firstPercentage) is not { } first
                || !SkipComma()
                || ReadMixedColor(restriction, out var secondPercentage) is not { } second)
            {
                return null;
            }

            return new CssColorMixValue(interpolation ?? CssColorInterpolation.Default, first, firstPercentage, second, secondPercentage);
        }
    }

    // The percentage can be on both sides of the color.
    private CssValue? ReadMixedColor(CssColorRestriction restriction, out CssValue? percentage)
    {
        var color = ReadColor(restriction);
        percentage = ReadPercentage(CssNumberRange.All);
        if (percentage is not null && !IsPossibleColorPart(percentage, restriction))
        {
            return null;
        }

        color ??= ReadColor(restriction);
        return percentage is CssNumericValue { Number: < 0 or > FullPercentage }
            ? null
            : color;
    }

    // Reads "in hsl longer hue". The result is false if there is an error. The method is null if
    // the word "in" is missing.
    private bool ReadColorInterpolation(out CssColorInterpolation? interpolation)
    {
        interpolation = null;
        if (!SkipKeyword(CssValueKeyword.In))
        {
            return true;
        }

        if (PeekKeyword() is not { } name || FindInterpolationSpace(name) is not { } space)
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        CssHueInterpolation? hue = null;
        if (CssColorSpaces.GetHuePart(space) is not CssColorParts.None)
        {
            hue = PeekKeyword() switch
            {
                CssValueKeyword.Shorter => CssHueInterpolation.Shorter,
                CssValueKeyword.Longer => CssHueInterpolation.Longer,
                CssValueKeyword.Increasing => CssHueInterpolation.Increasing,
                CssValueKeyword.Decreasing => CssHueInterpolation.Decreasing,
                _ => null,
            };
        }

        if (hue is not null)
        {
            _stream.ReadAndSkipWhiteSpace();
            if (!SkipKeyword(CssValueKeyword.Hue))
            {
                return false;
            }
        }

        interpolation = new CssColorInterpolation(space, hue ?? CssHueInterpolation.Shorter);
        return true;
    }

    // The words "rgb", "rgba" and "hsla" are only functions.
    private static CssColorSpace? FindInterpolationSpace(CssValueKeyword name)
    {
        return name is CssValueKeyword.Rgb or CssValueKeyword.Rgba or CssValueKeyword.Hsla
            ? null
            : CssColorSpaces.FindPredefined(name) ?? CssColorSpaces.FindFunction(name);
    }

    // Reads all other functions, such as "rgb(255, 0, 0)" and "color(from red srgb r g b)". In
    // "color()", the space is the first argument.
    private CssValue? ReadColorFunction(CssColorSpace? functionSpace, CssColorRestriction restriction)
    {
        return ReadFunction(ReadArguments);

        CssValue? ReadArguments()
        {
            CssValue? origin = null;
            if (SkipKeyword(CssValueKeyword.From))
            {
                origin = ReadColor(restriction);
                if (origin is null)
                {
                    return null;
                }
            }

            if ((functionSpace ?? ReadPredefinedSpace()) is not { } space)
            {
                return null;
            }

            var names = CssColorSpaces.GetChannels(space);
            var channelNames = origin is null
                ? null
                : new CssColorChannels(names.Add(CssValueKeyword.Alpha), []);
            var channels = ImmutableArray.CreateBuilder<CssValue>(CssColorSpaces.ChannelCount);
            var commaCount = 0;
            foreach (var name in names)
            {
                if (ReadColorPart(channelNames, name is CssValueKeyword.H, restriction) is not { } channel)
                {
                    return null;
                }

                channels.Add(channel);
                if (channels.Count < CssColorSpaces.ChannelCount && SkipComma())
                {
                    commaCount++;
                }
            }

            // Either all separators are commas or none of them.
            if (commaCount == 1)
            {
                return null;
            }

            var hasCommas = commaCount > 0;
            CssValue? alpha = null;
            var hasAlpha = hasCommas
                ? SkipComma()
                : SkipSlash();
            if (hasAlpha)
            {
                alpha = ReadColorPart(channelNames, false, restriction);
                if (alpha is null)
                {
                    return null;
                }
            }

            if (hasCommas && (origin is not null || !IsValidWithCommas(space, channels, alpha)))
            {
                return null;
            }

            return origin is null && FindColor(space, channels, alpha, hasCommas) is { } color
                ? new CssColorValue(color)
                : new CssColorFunctionValue(space, origin, channels.DrainToImmutable(), alpha);
        }
    }

    private CssColorSpace? ReadPredefinedSpace()
    {
        if (PeekKeyword() is not { } name || CssColorSpaces.FindPredefined(name) is not { } space)
        {
            return null;
        }

        _stream.ReadAndSkipWhiteSpace();
        return space;
    }

    // Reads a channel or alpha. A hue is an angle or a number, and all others are a number or a
    // percentage. In a relative color, the names of the other color's channels are also possible.
    private CssValue? ReadColorPart(CssColorChannels? channels, bool isHue, CssColorRestriction restriction)
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var part = isHue
            ? ReadAngle() ?? ReadNumber(CssNumberRange.All)
            : ReadNumber(CssNumberRange.All) ?? ReadPercentage(CssNumberRange.All);
        if (part is null && channels is not null)
        {
            var otherCategory = isHue
                ? CssMathCategory.Angle
                : CssMathCategory.Percentage;
            part = ReadCalculation(CssNumberRange.All, CssMathOptions.Percentage, channels, CssMathCategory.Number, otherCategory);
            if (part is null && PeekKeyword() is { } name && channels.Find(name) is not null)
            {
                part = ReadKeyword(name);
            }
        }

        return part is not null && IsPossibleColorPart(part, restriction)
            ? part
            : null;
    }

    private static bool IsPossibleColorPart(CssValue part, CssColorRestriction restriction)
    {
        return restriction is CssColorRestriction.None || part is not CssMathValue { Node.DependsOnElement: true };
    }

    // The old form with commas is less flexible.
    private static bool IsValidWithCommas(CssColorSpace space, ImmutableArray<CssValue>.Builder channels, CssValue? alpha)
    {
        if (space is not (CssColorSpace.Rgb or CssColorSpace.Hsl) || alpha is CssKeywordValue)
        {
            return false;
        }

        foreach (var channel in channels)
        {
            if (channel is CssKeywordValue)
            {
                return false;
            }
        }

        var isSecondPercentage = IsPercentage(channels[1]);
        var isThirdPercentage = IsPercentage(channels[2]);
        return space is CssColorSpace.Hsl
            ? isSecondPercentage && isThirdPercentage
            : IsPercentage(channels[0]) == isSecondPercentage && isSecondPercentage == isThirdPercentage;
    }

    private static bool IsPercentage(CssValue? value)
    {
        return value is CssNumericValue { IsPercentage: true } or CssMathValue { Category: CssMathCategory.Percentage };
    }

    // Calculates the color. The result is null if it depends on something that the parser does not
    // know.
    private static CssColor? FindColor(CssColorSpace space, ImmutableArray<CssValue>.Builder values, CssValue? alphaValue, bool hasCommas)
    {
        var channels = new double?[CssColorSpaces.ChannelCount];
        for (var i = 0; i < channels.Length; i++)
        {
            if (values[i] is CssKeywordValue)
            {
                continue;
            }

            if (FindColorNumber(space, values[i]) is not { } number)
            {
                return null;
            }

            channels[i] = number.Unit switch
            {
                CssUnit.Percentage => LimitToFinite(number.Number) / FullPercentage * CssColorSpaces.GetScale(space)[i],
                CssUnit.Number or CssUnit.Integer => number.Number,
                _ => number.Number * CssUnits.GetCanonicalFactor(number.Unit),
            };
        }

        double? alpha = 1;
        if (alphaValue is CssKeywordValue)
        {
            alpha = null;
        }
        else if (alphaValue is not null)
        {
            if (FindColorNumber(space, alphaValue) is not { } number)
            {
                return null;
            }

            var factor = number.IsPercentage
                ? 1 / FullPercentage
                : 1;
            alpha = double.Clamp(LimitToFinite(number.Number) * factor, 0, 1);
        }

        return CreateColor(space, channels, alpha, false, hasCommas);
    }

    // For the old functions, a calculation that consists of one number counts as that number. A
    // division by zero results in zero.
    private static CssNumericValue? FindColorNumber(CssColorSpace space, CssValue value)
    {
        return value switch
        {
            CssNumericValue number => number,
            CssMathValue { Node: CssMathNumber { Number: double.NaN } node } when CssColorSpaces.IsLegacy(space) => CssNumericValue.Create(0, node.Unit),
            CssMathValue { Node: CssMathNumber node } when CssColorSpaces.IsLegacy(space) => CssNumericValue.Create(node.Number, node.Unit),
            _ => null,
        };
    }

    private static double LimitToFinite(double number)
    {
        return double.IsNaN(number)
            ? 0
            : double.Clamp(number, double.MinValue, double.MaxValue);
    }

    // Creates a color from the numbers in the source. The style engine also calls this for the
    // results of calculations. A relative color can be outside of the usual range, because other
    // calculations can use it.
    public static CssColor CreateColor(CssColorSpace space, ReadOnlySpan<double?> numbers, double? alpha, bool isRelative, bool hasCommas)
    {
        Span<double?> channels = [.. numbers];
        for (var i = 0; i < channels.Length; i++)
        {
            if (channels[i] is not { } number)
            {
                continue;
            }

            var isHue = (int)CssColorSpaces.GetHuePart(space) == 1 << i;
            if (isHue)
            {
                channels[i] = double.IsFinite(number)
                    ? ((number % FullTurn) + FullTurn) % FullTurn
                    : 0;
            }
            else if (space is CssColorSpace.Rgb)
            {
                channels[i] = LimitByte(number, isRelative);
            }
            else if (space is CssColorSpace.Hsl or CssColorSpace.Hwb)
            {
                channels[i] = LimitFraction(number / FullPercentage, isRelative, hasCommas);
            }
        }

        // The old form only has 256 different values for alpha.
        var roundedAlpha = space is CssColorSpace.Rgb && hasCommas && alpha is not null
            ? System.Math.Round(alpha.Value * ByteMaximum, MidpointRounding.AwayFromZero) / ByteMaximum
            : alpha;
        return CssColor.Create(space, channels[0], channels[1], channels[2], roundedAlpha);
    }

    private static double LimitByte(double number, bool isRelative)
    {
        if (!double.IsFinite(number))
        {
            return number > 0
                ? ByteMaximum
                : 0;
        }

        return isRelative
            ? number
            : double.Clamp(number, 0, ByteMaximum);
    }

    private static double LimitFraction(double number, bool isRelative, bool hasCommas)
    {
        if (hasCommas)
        {
            return double.Clamp(number, 0, 1);
        }

        return isRelative
            ? number
            : double.Max(number, 0);
    }
}
