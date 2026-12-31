// Copyright 2013 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style.Animations;

// Adds two computed values with a weight for each of them. For a value between two others, the sum
// of both weights is 1. The results are null if the values do not have the same structure. The
// other file contains shapes.
internal sealed partial class ValueMixer
{
    private const double FullPercentage = 100;

    private readonly double _firstWeight;
    private readonly double _secondWeight;
    private readonly CssNumberRange _range;

    // The color that "currentcolor" stands for, or null if it is not known
    private readonly CssColor? _textColor;

    // How many parts the result can have
    private readonly int _maximumLength;

    // Whether the result is the sum of both values, and not one between them.
    public bool IsSum { get; }

    // The place between both values
    public double Progress => _secondWeight;

    private ValueMixer(double firstWeight, double secondWeight, int maximumLength, CssNumberRange range, CssColor? textColor, bool isSum)
    {
        _firstWeight = firstWeight;
        _secondWeight = secondWeight;
        _maximumLength = maximumLength;
        _range = range;
        _textColor = textColor;
        IsSum = isSum;
    }

    // The progress is 0 at the first value and 1 at the second one. It can also be outside of them.
    public static ValueMixer CreateBetween(double progress, int maximumLength, CssNumberRange range = CssNumberRange.All, CssColor? textColor = null)
    {
        return new ValueMixer(1 - progress, progress, maximumLength, range, textColor, false);
    }

    // Adds both values in full.
    public static ValueMixer CreateSum(int maximumLength, CssColor? textColor = null)
    {
        return new ValueMixer(1, 1, maximumLength, CssNumberRange.All, textColor, true);
    }

    public CssValue? Mix(CssValue first, CssValue second)
    {
        // A sum of two equal words is the same word, but this is not true for numbers and colors.
        var isColor = CssColorComputer.IsColor(first);
        if (CssValue.AreEqual(first, second) && (!IsSum || (first is CssKeywordValue && !isColor)))
        {
            return first;
        }

        switch (first)
        {
            case CssNumericValue or CssMathValue:
                return MixNumbers(first, second);
            case CssListValue firstList when second is CssListValue secondList && firstList.Separator == secondList.Separator:
                return MixAll(firstList.Values, secondList.Values) is { } values
                    ? new CssListValue(firstList.Separator, values)
                    : null;
            case CssPairValue firstPair when second is CssPairValue secondPair:
                return MixPairs(firstPair, secondPair);
            case CssSidesValue firstSides when second is CssSidesValue secondSides:
                return MixSides(firstSides, secondSides);
            case CssFunctionValue firstFunction when second is CssFunctionValue secondFunction && firstFunction.Name == secondFunction.Name:
                return MixAll(firstFunction.Arguments, secondFunction.Arguments) is { } arguments
                    ? new CssFunctionValue(firstFunction.Name, arguments, firstFunction.Separator)
                    : null;
            case CssImageSliceValue firstSlice when second is CssImageSliceValue secondSlice && firstSlice.IsFilled == secondSlice.IsFilled:
                return MixSides(firstSlice.Offsets, secondSlice.Offsets) is { } offsets
                    ? new CssImageSliceValue(offsets, firstSlice.IsFilled)
                    : null;
            case CssShadowValue firstShadow when second is CssShadowValue secondShadow:
                return MixShadows(firstShadow, secondShadow);
            case CssFontSettingValue firstSetting when second is CssFontSettingValue secondSetting && firstSetting.Tag == secondSetting.Tag:
                return MixNumbers(firstSetting.Value, secondSetting.Value) is { } setting
                    ? new CssFontSettingValue(firstSetting.Tag, setting, firstSetting.IsVariation)
                    : null;
            default:
                return isColor && CssColorComputer.IsColor(second)
                    ? MixColors(first, second)
                    : MixShapes(first, second);
        }
    }

    // The relation between width and height. Its logarithm changes evenly, so that both sides have
    // the same importance.
    public CssValue? MixRatios(CssRatioValue first, CssRatioValue second)
    {
        var isKnown = first is { Width: CssNumericValue { Number: > 0 }, Height: CssNumericValue { Number: > 0 } }
            && second is { Width: CssNumericValue { Number: > 0 }, Height: CssNumericValue { Number: > 0 } };
        if (!isKnown)
        {
            return null;
        }

        var firstLogarithm = System.Math.Log(((CssNumericValue)first.Width).Number / ((CssNumericValue)first.Height).Number);
        var secondLogarithm = System.Math.Log(((CssNumericValue)second.Width).Number / ((CssNumericValue)second.Height).Number);
        var ratio = System.Math.Exp((firstLogarithm * _firstWeight) + (secondLogarithm * _secondWeight));
        return new CssRatioValue(CssNumericValue.Create(ratio, CssUnit.Number), CssNumericValue.Create(1, CssUnit.Number));
    }

    // Old colors are mixed as red, green and blue. If one of them has another color space, the
    // change looks even to the eye.
    public CssValue? MixColors(CssValue first, CssValue second)
    {
        var firstValue = Resolve(first);
        var secondValue = Resolve(second);
        var hasOldColors = firstValue is not CssColorValue { Color.IsLegacy: false } && secondValue is not CssColorValue { Color.IsLegacy: false };
        if (firstValue is CssColorValue firstColor && secondValue is CssColorValue secondColor)
        {
            var space = hasOldColors
                ? CssColorSpace.Rgb
                : CssColorSpace.Oklab;
            return IsSum
                ? new CssColorValue(AddColors(firstColor.Color, secondColor.Color))
                : new CssColorValue(CssColor.Interpolate(new CssColorInterpolation(space, CssHueInterpolation.Shorter), firstColor.Color, secondColor.Color, (float)_secondWeight));
        }

        // If the color of the text is not known yet, the function for mixtures stands for the
        // result.
        var isMixture = !IsSum && CssColorComputer.IsColor(firstValue) && CssColorComputer.IsColor(secondValue);
        if (!isMixture)
        {
            return null;
        }

        var mixingSpace = hasOldColors
            ? CssColorSpace.Srgb
            : CssColorSpace.Oklab;
        return new CssColorMixValue(
            new CssColorInterpolation(mixingSpace, CssHueInterpolation.Shorter),
            firstValue,
            null,
            secondValue,
            CssNumericValue.Create(double.Clamp(_secondWeight, 0, 1) * FullPercentage, CssUnit.Percentage));
    }

    // The result is null if one of the numbers is a length, for example, and the other one is not.
    public CssValue? MixNumbers(CssValue first, CssValue second)
    {
        if (first is CssNumericValue firstNumber && second is CssNumericValue secondNumber)
        {
            var firstUnit = GetCommonUnit(firstNumber.Unit);
            if (firstUnit == GetCommonUnit(secondNumber.Unit))
            {
                return CssNumericValue.Create(Limit((firstNumber.Number * _firstWeight) + (secondNumber.Number * _secondWeight)), firstUnit);
            }
        }

        if (FindNode(first) is not { } firstNode || FindNode(second) is not { } secondNode)
        {
            return null;
        }

        // The size in "calc-size(auto, size / 2)" stays, and only the calculation changes.
        if (CssCalculatedSize.IsCalculatedSize(firstNode) || CssCalculatedSize.IsCalculatedSize(secondNode))
        {
            return MixCalculatedSizes(firstNode, secondNode) is { } size
                ? new CssMathValue(size, _range)
                : null;
        }

        return AddNodes(firstNode, secondNode) is { } sum
            ? new CssMathValue(sum, _range)
            : null;
    }

    // Everything that a list or a function contains, one after the other
    public ImmutableArray<CssValue>? MixAll(ImmutableArray<CssValue> first, ImmutableArray<CssValue> second)
    {
        if (first.Length != second.Length)
        {
            return null;
        }

        var output = ImmutableArray.CreateBuilder<CssValue>(first.Length);
        for (var i = 0; i < first.Length; i++)
        {
            if (Mix(first[i], second[i]) is not { } value)
            {
                return null;
            }

            output.Add(value);
        }

        return output.MoveToImmutable();
    }

    private static CssUnit GetCommonUnit(CssUnit unit)
    {
        return unit is CssUnit.Integer
            ? CssUnit.Number
            : unit;
    }

    // Calculations can only add numbers with a type. The fractions of a grid, for example, do not
    // have one.
    private static CssMathNode? FindNode(CssValue value)
    {
        var node = value switch
        {
            CssNumericValue number => CssMathNumber.Create(number.Number, number.Unit),
            CssMathValue calculation => calculation.Node,
            _ => null,
        };
        return node is null or { Category: CssMathCategory.Other or CssMathCategory.Identifier or CssMathCategory.Intermediate }
            ? null
            : node;
    }

    // The channels contain alpha, so that a transparent color does not change anything.
    private static CssColor AddColors(CssColor first, CssColor second)
    {
        var firstColor = first.ConvertTo(CssColorSpace.Rgb);
        var secondColor = second.ConvertTo(CssColorSpace.Rgb);
        var alpha = float.Min(firstColor.Alpha + secondColor.Alpha, 1);
        if (alpha == 0)
        {
            return firstColor;
        }

        var channels = ((firstColor.Channels * firstColor.Alpha) + (secondColor.Channels * secondColor.Alpha)) / alpha;
        return CssColor.Create(CssColorSpace.Rgb, channels.X, channels.Y, channels.Z, alpha);
    }

    private static CssMathNode? Scale(CssMathNode node, double weight)
    {
        if (weight == 1)
        {
            return node;
        }

        // A calculation such as "2 * size" stays as short as it is.
        if (node is CssMathOperation { Operator: CssMathOperator.Multiply, Operands: [var first, var second] })
        {
            var factor = first as CssMathNumber ?? second as CssMathNumber;
            if (factor is { Unit: CssUnit.Number })
            {
                var rest = factor == first
                    ? second
                    : first;
                return Scale(rest, factor.Number * weight);
            }
        }

        return CssMathBuilder.CreateArithmetic(node, CssMathNumber.Create(weight, CssUnit.Number), CssMathOperator.Multiply);
    }

    // The word "currentcolor" gets its meaning before the color of a child can be another one.
    private CssValue Resolve(CssValue color)
    {
        return _textColor is null || color is CssColorValue
            ? color
            : CssColorComputer.Compute(color, new ResolvedValueContext(1, _textColor));
    }

    private double Limit(double number)
    {
        var minimum = _range is CssNumberRange.NonNegative
            ? 0
            : float.MinValue;
        return double.Clamp(number, minimum, float.MaxValue);
    }

    private CssMathNode? AddNodes(CssMathNode first, CssMathNode second)
    {
        return Scale(first, _firstWeight) is { } scaledFirst && Scale(second, _secondWeight) is { } scaledSecond
            ? CssMathBuilder.CreateArithmetic(scaledFirst, scaledSecond, CssMathOperator.Add)
            : null;
    }

    // At least one of the two is a function of this kind. A length on the other side does not
    // depend on the size.
    private CssMathNode? MixCalculatedSizes(CssMathNode first, CssMathNode second)
    {
        if (CssCalculatedSize.IsCalculatedSize(first) && CssCalculatedSize.IsCalculatedSize(second))
        {
            return CssCalculatedSize.Create((CssMathOperation)first, _maximumLength) is { } firstSize
                && CssCalculatedSize.Create((CssMathOperation)second, _maximumLength) is { } secondSize
                && firstSize.FindCommonBasis(secondSize) is { } basis
                && AddNodes(firstSize.Calculation, secondSize.Calculation) is { } sum
                    ? CssMathBuilder.CreateCalculatedSize(basis, sum)
                    : null;
        }

        var isFirst = CssCalculatedSize.IsCalculatedSize(first);
        var size = isFirst
            ? (CssMathOperation)first
            : (CssMathOperation)second;
        var calculation = isFirst
            ? AddNodes(size.Operands[1], second)
            : AddNodes(first, size.Operands[1]);
        return calculation is null
            ? null
            : CssMathBuilder.CreateCalculatedSize(size.Operands[0], calculation);
    }

    private CssPairValue? MixPairs(CssPairValue first, CssPairValue second)
    {
        return Mix(first.First, second.First) is { } start && Mix(first.Second, second.Second) is { } end
            ? new CssPairValue(start, end, first.KeepsIdentical)
            : null;
    }

    private CssSidesValue? MixSides(CssSidesValue first, CssSidesValue second)
    {
        return MixAll([first.Top, first.Right, first.Bottom, first.Left], [second.Top, second.Right, second.Bottom, second.Left]) is { } sides
            ? new CssSidesValue(sides)
            : null;
    }

    private ValueMixer WithoutNegativeNumbers()
    {
        return new ValueMixer(_firstWeight, _secondWeight, _maximumLength, CssNumberRange.NonNegative, _textColor, IsSum);
    }

    // A shadow inside of a box never becomes one outside of it. Only the shadow of a box has a
    // spread.
    private CssShadowValue? MixShadows(CssShadowValue first, CssShadowValue second)
    {
        if (first.IsInset != second.IsInset)
        {
            return null;
        }

        var zero = CssNumericValue.Create(0, CssUnit.Pixel);
        var textColor = CssKeywordValue.Create(CssValueKeyword.Currentcolor);
        var color = MixColors(first.Color ?? textColor, second.Color ?? textColor);
        var horizontalOffset = MixNumbers(first.HorizontalOffset, second.HorizontalOffset);
        var verticalOffset = MixNumbers(first.VerticalOffset, second.VerticalOffset);
        var blur = WithoutNegativeNumbers().MixNumbers(first.Blur ?? zero, second.Blur ?? zero);
        var spread = MixNumbers(first.Spread ?? zero, second.Spread ?? zero);
        if (color is null || horizontalOffset is null || verticalOffset is null || blur is null || spread is null)
        {
            return null;
        }

        var usedSpread = first.IsBoxShadow
            ? spread
            : null;
        return new CssShadowValue(color, horizontalOffset, verticalOffset, blur, usedSpread, first.IsInset, first.IsBoxShadow);
    }
}
