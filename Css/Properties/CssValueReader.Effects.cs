// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;

namespace Std.Html.Css.Properties;

// Shadows, filters and transforms.
internal sealed partial class CssValueReader
{
    private const int FlatMatrixLength = 6;
    private const int SpatialMatrixLength = 16;

    // Reads shadows with commas between them, or the word "none".
    public CssValue? ReadShadow(bool allowsInset)
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.None) ?? ReadCommaList(() => ReadSingleShadow(allowsInset));
    }

    // Reads "red 1px 2px 3px 4px inset", where the color and the word "inset" can be on both sides. Only the shadow of a box
    // has the last two parts.
    public CssShadowValue? ReadSingleShadow(bool allowsInset)
    {
        var color = ReadColor();
        var isInset = false;
        if (PeekKeyword() is CssValueKeyword.Inset)
        {
            if (!allowsInset)
            {
                return null;
            }

            _stream.ReadAndSkipWhiteSpace();
            isInset = true;
            color ??= ReadColor();
        }

        if (ReadLength(CssNumberRange.All) is not { } horizontalOffset || ReadLength(CssNumberRange.All) is not { } verticalOffset)
        {
            return null;
        }

        var blur = ReadLength(CssNumberRange.NonNegative);
        var spread = blur is not null && allowsInset
            ? ReadLength(CssNumberRange.All)
            : null;
        color ??= ReadColor();
        if (PeekKeyword() is CssValueKeyword.Inset)
        {
            if (!allowsInset || isInset)
            {
                return null;
            }

            _stream.ReadAndSkipWhiteSpace();
            isInset = true;
            color ??= ReadColor();
        }

        return new CssShadowValue(color, horizontalOffset, verticalOffset, blur, spread, isInset);
    }

    // Reads filters one after the other, or the word "none". An address stands for a filter in SVG.
    private CssValue? ReadFilterList()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var filters = ImmutableArray.CreateBuilder<CssValue>();
        while (((CssValue?)ReadUrl() ?? ReadFilter()) is { } filter)
        {
            filters.Add(filter);
        }

        return filters.Count == 0
            ? null
            : new CssListValue(CssListSeparator.Space, filters.DrainToImmutable());
    }

    // All filters except the shadow have a default, so that the argument can be missing.
    private CssFunctionValue? ReadFilter()
    {
        var function = PeekFunction();
        var isFilter = function is
            CssValueKeyword.Invert or
            CssValueKeyword.Grayscale or
            CssValueKeyword.Sepia or
            CssValueKeyword.Saturate or
            CssValueKeyword.HueRotate or
            CssValueKeyword.Opacity or
            CssValueKeyword.Brightness or
            CssValueKeyword.Contrast or
            CssValueKeyword.Blur or
            CssValueKeyword.DropShadow;
        return isFilter
            ? ReadFunction(ReadArguments)
            : null;

        CssFunctionValue? ReadArguments()
        {
            var name = function.GetValueOrDefault();
            if (_stream.IsAtEnd && name is not CssValueKeyword.DropShadow)
            {
                return new CssFunctionValue(name, []);
            }

            var argument = name switch
            {
                CssValueKeyword.DropShadow => ReadSingleShadow(false),
                CssValueKeyword.HueRotate => ReadAngle(true),
                CssValueKeyword.Blur => ReadLength(CssNumberRange.NonNegative),
                _ => ReadFilterAmount(name),
            };
            return argument is null
                ? null
                : new CssFunctionValue(name, [argument]);
        }
    }

    // Some filters do not have an effect above 100 percent.
    private CssValue? ReadFilterAmount(CssValueKeyword filter)
    {
        var amount = ReadPercentage(CssNumberRange.NonNegative) ?? ReadNumber(CssNumberRange.NonNegative);
        var isLimited = filter is
            CssValueKeyword.Grayscale or
            CssValueKeyword.Invert or
            CssValueKeyword.Opacity or
            CssValueKeyword.Sepia;
        if (!isLimited || amount is not CssNumericValue number)
        {
            return amount;
        }

        var maximum = number.IsPercentage
            ? FullPercentage
            : 1;
        return CssNumericValue.Create(double.Min(number.Number, maximum), number.Unit);
    }

    // Reads transforms one after the other, or the word "none".
    public CssValue? ReadTransformList()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var transforms = ImmutableArray.CreateBuilder<CssValue>();
        while (ReadTransform() is { } transform)
        {
            transforms.Add(transform);
        }

        return transforms.Count == 0
            ? null
            : new CssListValue(CssListSeparator.Space, transforms.DrainToImmutable());
    }

    public CssFunctionValue? ReadTransform()
    {
        if (PeekFunction() is not { } function)
        {
            return null;
        }

        return function switch
        {
            CssValueKeyword.RotateX or
            CssValueKeyword.RotateY or
            CssValueKeyword.RotateZ or
            CssValueKeyword.Rotate or
            CssValueKeyword.SkewX or
            CssValueKeyword.SkewY => ReadTransformFunction(function, 1, 1, _ => ReadAngle(true)),
            CssValueKeyword.Skew => ReadTransformFunction(function, 1, 2, _ => ReadAngle(true)),
            CssValueKeyword.ScaleX or
            CssValueKeyword.ScaleY or
            CssValueKeyword.ScaleZ => ReadTransformFunction(function, 1, 1, _ => ReadNumberOrPercentage(CssNumberRange.All)),
            CssValueKeyword.Scale => ReadTransformFunction(function, 1, 2, _ => ReadNumberOrPercentage(CssNumberRange.All)),
            CssValueKeyword.Scale3d => ReadTransformFunction(function, 3, 3, _ => ReadNumberOrPercentage(CssNumberRange.All)),
            CssValueKeyword.Perspective => ReadTransformFunction(function, 1, 1, _ => ReadPerspectiveDistance()),
            CssValueKeyword.TranslateX or
            CssValueKeyword.TranslateY => ReadTransformFunction(function, 1, 1, _ => ReadLengthOrPercentage(CssNumberRange.All)),
            CssValueKeyword.Translate => ReadTransformFunction(function, 1, 2, _ => ReadLengthOrPercentage(CssNumberRange.All)),
            CssValueKeyword.TranslateZ => ReadTransformFunction(function, 1, 1, _ => ReadLength(CssNumberRange.All)),
            CssValueKeyword.Translate3d => ReadTransformFunction(function, 3, 3, ReadTranslation),
            CssValueKeyword.Matrix =>
                ReadTransformFunction(function, FlatMatrixLength, FlatMatrixLength, _ => ReadNumber(CssNumberRange.All)),
            CssValueKeyword.Matrix3d =>
                ReadTransformFunction(function, SpatialMatrixLength, SpatialMatrixLength, _ => ReadNumber(CssNumberRange.All)),
            CssValueKeyword.Rotate3d => ReadTransformFunction(function, 4, 4, ReadRotation),
            _ => null,
        };

        // The third value is the depth, which cannot be a percentage.
        CssValue? ReadTranslation(int index)
        {
            return index == 2
                ? ReadLength(CssNumberRange.All)
                : ReadLengthOrPercentage(CssNumberRange.All);
        }

        // Three numbers are the axis, and the last value is the angle.
        CssValue? ReadRotation(int index)
        {
            return index == 3
                ? ReadAngle(true)
                : ReadNumber(CssNumberRange.All);
        }
    }

    // With the old name of the property, the unit is optional.
    private CssValue? ReadPerspectiveDistance()
    {
        var distance = ReadLength(CssNumberRange.NonNegative) ?? ReadKeyword(CssValueKeyword.None);
        if (distance is not null || !_isAlias)
        {
            return distance;
        }

        var number = ReadNumber(CssNumberRange.NonNegative) switch
        {
            CssNumericValue value => value.Number,
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
        return number is null
            ? null
            : CssNumericValue.Create(number.Value, CssUnit.Pixel);
    }

    private CssFunctionValue? ReadTransformFunction(
        CssValueKeyword function,
        int minimumCount,
        int maximumCount,
        Func<int, CssValue?> readArgument)
    {
        return ReadFunction(ReadArguments);

        CssFunctionValue? ReadArguments()
        {
            var arguments = ImmutableArray.CreateBuilder<CssValue>(maximumCount);
            do
            {
                if (arguments.Count == maximumCount || readArgument(arguments.Count) is not { } argument)
                {
                    return null;
                }

                arguments.Add(argument);
            }
            while (SkipComma());

            return arguments.Count < minimumCount
                ? null
                : new CssFunctionValue(function, arguments.DrainToImmutable());
        }
    }

    // Reads values with commas between them. The result is null if one of them is not valid.
    private CssListValue? ReadCommaList(Func<CssValue?> readValue)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            if (readValue() is not { } value)
            {
                return null;
            }

            values.Add(value);
        }
        while (SkipComma());

        return new CssListValue(CssListSeparator.Comma, values.DrainToImmutable());
    }
}
