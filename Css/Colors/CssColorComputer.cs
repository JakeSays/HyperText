using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css.Math;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Colors;

// Computes color functions for an element. Most colors are known then. The others contain the word
// "currentcolor", and depend on the color of the text.
internal static class CssColorComputer
{
    private const double FullPercentage = 100;
    private const double ByteMaximum = 255;

    // Whether the value is one that this class can compute.
    public static bool IsColor(CssValue value)
    {
        return value is CssColorValue or CssColorFunctionValue or CssColorMixValue or CssAlphaColorValue or CssContrastColorValue
            || (value is CssKeywordValue { Keyword: var keyword } && CssColorKeywords.IsColor(keyword))
            || (value is CssLightDarkValue lightDark && IsColor(lightDark.Light));
    }

    // The result is a color, the word "currentcolor", or a function that contains this word.
    public static CssValue Compute(CssValue value, CssValueContext context)
    {
        var computed = ComputeParts(value, context);
        return computed is not CssColorValue && FindColor(computed, context.TextColor) is { } color
            ? new CssColorValue(color)
            : computed;
    }

    // Finds the color of a computed value. The result is null if the value depends on the color of
    // the text, and that is null.
    public static CssColor? FindColor(CssValue value, CssColor? textColor)
    {
        // The result of a calculation can be more precise than the 256 steps of the old colors, and
        // outside of their range.
        var isCalculated = value is CssColorFunctionValue { Origin: not null } or CssColorMixValue or CssAlphaColorValue;
        var color = FindUnconvertedColor(value, textColor);
        return isCalculated && color is { IsLegacy: true } legacyColor
            ? legacyColor.ConvertTo(CssColorSpace.Srgb)
            : color;
    }

    private static CssColor? FindUnconvertedColor(CssValue value, CssColor? textColor)
    {
        return value switch
        {
            CssColorValue color => color.Color,
            CssKeywordValue { Keyword: CssValueKeyword.Currentcolor } => textColor,
            CssColorFunctionValue { Origin: null } function => FindAbsoluteColor(function),
            CssColorFunctionValue { Origin: { } origin } function => FindRelativeColor(function, FindColor(origin, textColor)),
            CssColorMixValue mix => Mix(mix, FindColor(mix.First, textColor), FindColor(mix.Second, textColor)),
            CssAlphaColorValue alpha => ChangeAlpha(alpha, FindColor(alpha.Origin, textColor)),
            CssContrastColorValue contrast => FindContrast(FindColor(contrast.Color, textColor)),
            _ => throw new InvalidOperationException($"The value '{value}' is not a color."),
        };
    }

    private static CssValue ComputeParts(CssValue value, CssValueContext context)
    {
        switch (value)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.Currentcolor }:
            case CssColorValue:
                return value;
            case CssKeywordValue { Keyword: var keyword }:
                return new CssColorValue(FindKeywordColor(keyword, context));
            case CssLightDarkValue lightDark:
                var selected = context.IsDark
                    ? lightDark.Dark
                    : lightDark.Light;
                return Compute(selected, context);
            case CssColorFunctionValue function:
                var origin = function.Origin is null
                    ? null
                    : Compute(function.Origin, context);
                var channels = CssValue.ComputeAll(function.Channels, context);
                return new CssColorFunctionValue(function.Space, origin, channels, function.Alpha?.Compute(context));
            case CssColorMixValue mix:
                return new CssColorMixValue(
                    mix.Interpolation,
                    Compute(mix.First, context),
                    mix.FirstPercentage?.Compute(context),
                    Compute(mix.Second, context),
                    mix.SecondPercentage?.Compute(context));
            case CssAlphaColorValue alpha:
                return new CssAlphaColorValue(Compute(alpha.Origin, context), alpha.Alpha.Compute(context));
            case CssContrastColorValue contrast:
                return new CssContrastColorValue(Compute(contrast.Color, context));
            default:
                throw new InvalidOperationException($"The value '{value}' is not a color.");
        }
    }

    private static CssColor FindKeywordColor(CssValueKeyword keyword, CssValueContext context)
    {
        if (keyword is CssValueKeyword.Transparent)
        {
            return CssColor.CreateFromBytes(0);
        }

        return CssNamedColors.Find(keyword) is { } bytes
            ? CssColor.CreateFromBytes(bytes)
            : context.GetSystemColor(keyword);
    }

    private static CssColor FindAbsoluteColor(CssColorFunctionValue function)
    {
        return CreateColor(function, default, FindAlpha(function.Alpha, default, 1), false);
    }

    // The channels of the original color are variables in the calculations.
    private static CssColor? FindRelativeColor(CssColorFunctionValue function, CssColor? origin)
    {
        if (origin is null)
        {
            return null;
        }

        var color = origin.Value.ConvertTo(function.Space);
        var inputs = CreateInputs(color, CssColorSpaces.GetChannels(function.Space));
        return CreateColor(function, inputs, FindAlpha(function.Alpha, inputs, color.Alpha), true);
    }

    private static CssColor CreateColor(CssColorFunctionValue function, CssMathInputs inputs, double? alpha, bool isRelative)
    {
        var scale = CssColorSpaces.GetScale(function.Space);
        var numbers = new double?[function.Channels.Length];
        for (var i = 0; i < numbers.Length; i++)
        {
            numbers[i] = FindNumber(function.Channels[i], inputs, scale[i]);
        }

        return CssValueReader.CreateColor(function.Space, numbers, alpha, isRelative, false);
    }

    private static CssMathInputs CreateInputs(CssColor origin, ImmutableArray<CssValueKeyword> names)
    {
        var factors = GetFactors(origin.Space);
        var channels = origin.Channels * factors;
        ImmutableArray<double> values = [channels.X, channels.Y, channels.Z, origin.Alpha];
        return new CssMathInputs(new CssColorChannels(names.Add(CssValueKeyword.Alpha), values));
    }

    // The numbers in "hsl()" and "hwb()" go up to 100, but the color stores them as fractions.
    private static Vector3 GetFactors(CssColorSpace space)
    {
        const float Percentages = (float)FullPercentage;
        return space is CssColorSpace.Hsl or CssColorSpace.Hwb
            ? new Vector3(1, Percentages, Percentages)
            : Vector3.One;
    }

    private static double? FindAlpha(CssValue? value, CssMathInputs inputs, double defaultAlpha)
    {
        if (value is null)
        {
            return defaultAlpha;
        }

        return FindNumber(value, inputs, 1) is { } alpha
            ? double.Clamp(alpha, 0, 1)
            : null;
    }

    // The result is null for the word "none". The scale is the number that a percentage of 100
    // stands for.
    private static double? FindNumber(CssValue value, CssMathInputs inputs, double scale)
    {
        switch (value)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.None }:
                return null;
            case CssKeywordValue name:
                return inputs.Channels?.Find(name.Keyword)?.FindKnownNumber() ?? 0;
            case CssNumericValue { IsPercentage: true } percentage:
                return percentage.Number / FullPercentage * scale;
            case CssNumericValue number:
                return number.Number * CssUnits.GetCanonicalFactor(number.Unit);
            case CssMathValue calculation:
                var result = calculation.Limit(calculation.Node.Evaluate(inputs));
                return calculation.Category is CssMathCategory.Percentage
                    ? result / FullPercentage * scale
                    : result;
            default:
                throw new InvalidOperationException($"The value '{value}' is not a channel.");
        }
    }

    private static CssColor? Mix(CssColorMixValue mix, CssColor? first, CssColor? second)
    {
        if (first is null || second is null)
        {
            return null;
        }

        var firstShare = FindShare(mix.FirstPercentage);
        var secondShare = FindShare(mix.SecondPercentage);
        firstShare ??= 1 - (secondShare ?? 0.5);
        secondShare ??= 1 - firstShare;
        var sum = firstShare.Value + secondShare!.Value;
        if (sum == 0)
        {
            // The specification changed several times here. Chromium results in transparent black.
            return CssColor.Create(mix.Interpolation.Space, 0, 0, 0, 0);
        }

        var color = CssColor.Interpolate(mix.Interpolation, first.Value, second.Value, (float)(secondShare.Value / sum));
        return sum < 1
            ? color.MultiplyAlpha((float)sum)
            : color;
    }

    private static double? FindShare(CssValue? percentage)
    {
        return percentage is null
            ? null
            : double.Clamp(FindNumber(percentage, default, 1) ?? 0, 0, 1);
    }

    private static CssColor? ChangeAlpha(CssAlphaColorValue value, CssColor? origin)
    {
        if (origin is not { } color)
        {
            return null;
        }

        var alpha = FindAlpha(value.Alpha, CreateInputs(color, []), color.Alpha);
        return CssColor.Create(
            color.Space,
            GetPart(color.Channels.X, CssColorParts.First),
            GetPart(color.Channels.Y, CssColorParts.Second),
            GetPart(color.Channels.Z, CssColorParts.Third),
            alpha);

        double? GetPart(float number, CssColorParts part)
        {
            return color.MissingParts.HasFlag(part)
                ? null
                : number;
        }
    }

    // Chooses black or white, depending on which one is easier to read on the color.
    private static CssColor? FindContrast(CssColor? background)
    {
        if (background is null)
        {
            return null;
        }

        const double Flare = 0.05;
        var linear = background.Value.ConvertTo(CssColorSpace.SrgbLinear).Channels;
        var luminance = (0.2126 * linear.X) + (0.7152 * linear.Y) + (0.0722 * linear.Z);
        var whiteContrast = (1 + Flare) / (luminance + Flare);
        var blackContrast = (luminance + Flare) / Flare;
        return whiteContrast >= blackContrast
            ? CssColor.Create(CssColorSpace.Rgb, ByteMaximum, ByteMaximum, ByteMaximum, 1)
            : CssColor.Create(CssColorSpace.Rgb, 0, 0, 0, 1);
    }
}
