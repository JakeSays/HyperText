// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Images: addresses, gradients and functions that combine other images.
internal sealed partial class CssValueReader
{
    public CssValue? ReadImage(CssImageOptions options = CssImageOptions.Usual)
    {
        if (ReadUrl() is { } url)
        {
            return url;
        }

        if ((options & CssImageOptions.String) != 0 && ReadString() is { } address)
        {
            return new CssUrlValue(address.Text, _context.BaseAddress);
        }

        switch (PeekFunction())
        {
            case CssValueKeyword.ImageSet:
            case CssValueKeyword.WebkitImageSet:
                return (options & CssImageOptions.Set) != 0
                    ? ReadImageSet(options)
                    : null;
            case CssValueKeyword.LightDark:
                return ReadLightDark(() => ReadImageOrNone((options & CssImageOptions.Generated) | CssImageOptions.Set));
            case { } function:
                return (options & CssImageOptions.Generated) != 0
                    ? ReadGeneratedImage(function)
                    : null;
            case null:
                return null;
        }
    }

    public CssValue? ReadImageOrNone(CssImageOptions options = CssImageOptions.Usual)
    {
        return ReadKeyword(CssValueKeyword.None) ?? ReadImage(options);
    }

    private CssImageSetValue? ReadImageSet(CssImageOptions options)
    {
        return ReadFunction(ReadArguments);

        CssImageSetValue? ReadArguments()
        {
            var choices = ImmutableArray.CreateBuilder<CssImageChoice>();
            do
            {
                if (ReadImageChoice((options & CssImageOptions.Generated) | CssImageOptions.String) is not { } choice)
                {
                    return null;
                }

                choices.Add(choice);
            }
            while (SkipComma());

            return new CssImageSetValue(choices.DrainToImmutable());
        }
    }

    // The format can be on both sides of the resolution. Chromium needs a resolution with a known number.
    private CssImageChoice? ReadImageChoice(CssImageOptions options)
    {
        if (ReadImage(options) is not { } image)
        {
            return null;
        }

        var mimeType = ReadImageType();
        var resolution = ReadResolution();
        if (resolution is CssMathValue calculation && calculation.FindKnownNumber() is null)
        {
            return null;
        }

        mimeType ??= ReadImageType();
        return new CssImageChoice(image, resolution ?? CssNumericValue.Create(1, CssUnit.PixelRatio), mimeType?.Text);
    }

    private CssStringValue? ReadImageType()
    {
        return PeekFunction() is CssValueKeyword.Type
            ? ReadFunction(ReadString)
            : null;
    }

    private CssValue? ReadGeneratedImage(CssValueKeyword function)
    {
        return function switch
        {
            CssValueKeyword.LinearGradient => ReadFunction(() => ReadLinearGradient(false, false)),
            CssValueKeyword.RepeatingLinearGradient => ReadFunction(() => ReadLinearGradient(false, true)),
            CssValueKeyword.WebkitLinearGradient => ReadFunction(() => ReadLinearGradient(true, false)),
            CssValueKeyword.WebkitRepeatingLinearGradient => ReadFunction(() => ReadLinearGradient(true, true)),
            CssValueKeyword.RadialGradient => ReadFunction(() => ReadRadialGradient(false)),
            CssValueKeyword.RepeatingRadialGradient => ReadFunction(() => ReadRadialGradient(true)),
            CssValueKeyword.WebkitRadialGradient => ReadFunction(() => ReadPrefixedRadialGradient(false)),
            CssValueKeyword.WebkitRepeatingRadialGradient => ReadFunction(() => ReadPrefixedRadialGradient(true)),
            CssValueKeyword.ConicGradient => ReadFunction(() => ReadConicGradient(false)),
            CssValueKeyword.RepeatingConicGradient => ReadFunction(() => ReadConicGradient(true)),
            CssValueKeyword.WebkitGradient => ReadFunction(ReadPointGradient),
            CssValueKeyword.WebkitCrossFade => ReadFunction(ReadCrossFade),
            CssValueKeyword.Image => ReadFunction(ReadColorImage),
            CssValueKeyword.Paint => ReadFunction(ReadPaint),
            _ => null,
        };
    }

    private CssColorImageValue? ReadColorImage()
    {
        return ReadColor() is { } color
            ? new CssColorImageValue(color)
            : null;
    }

    // Only a script could define how to paint such an image. The value is still valid.
    private CssFunctionValue? ReadPaint()
    {
        return ReadIdentifier() is { } name
            ? new CssFunctionValue(CssValueKeyword.Paint, [name])
            : null;
    }

    private CssCrossFadeValue? ReadCrossFade()
    {
        if (ReadImageOrNone() is not { } first
            || !SkipComma()
            || ReadImageOrNone() is not { } second
            || !SkipComma()
            || ReadNumberOrPercentage(CssNumberRange.All) is not { } amount)
        {
            return null;
        }

        var limitedAmount = amount is CssNumericValue number
            ? CssNumericValue.Create(double.Clamp(number.Number, 0, 1), CssUnit.Number)
            : amount;
        return new CssCrossFadeValue(first, second, limitedAmount);
    }

    private CssLinearGradientValue? ReadLinearGradient(bool isPrefixed, bool isRepeating)
    {
        if (!ReadColorInterpolation(out var interpolation))
        {
            return null;
        }

        CssKeywordValue? horizontalSide = null;
        CssKeywordValue? verticalSide = null;
        var angle = ReadAngle(true);
        var needsComma = angle is not null;
        if (angle is null && (isPrefixed || SkipKeyword(CssValueKeyword.To)))
        {
            horizontalSide = ReadKeyword(CssValueKeyword.Left, CssValueKeyword.Right);
            verticalSide = ReadKeyword(CssValueKeyword.Bottom, CssValueKeyword.Top);
            horizontalSide ??= ReadKeyword(CssValueKeyword.Left, CssValueKeyword.Right);
            needsComma = horizontalSide is not null || verticalSide is not null;
            if (!needsComma)
            {
                if (!isPrefixed)
                {
                    return null;
                }

                verticalSide = CssKeywordValue.Create(CssValueKeyword.Top);
            }
        }

        // The color space can be on both sides of the direction.
        if (interpolation is null && !ReadColorInterpolation(out interpolation))
        {
            return null;
        }

        if ((needsComma || interpolation is not null) && !SkipComma())
        {
            return null;
        }

        return ReadColorStops(false, !isPrefixed) is { } stops
            ? new CssLinearGradientValue(isPrefixed, angle, horizontalSide, verticalSide, stops, isRepeating, interpolation)
            : null;
    }

    private CssRadialGradientValue? ReadRadialGradient(bool isRepeating)
    {
        if (!ReadColorInterpolation(out var interpolation)
            || !ReadRadialShape(out var shape, out var extent, out var horizontalSize, out var verticalSize)
            || !IsValidRadialShape(shape, extent, horizontalSize, verticalSize)
            || !ReadCenter(out var centerX, out var centerY))
        {
            return null;
        }

        if (interpolation is null && !ReadColorInterpolation(out interpolation))
        {
            return null;
        }

        var needsComma = shape is not null
            || extent is not null
            || horizontalSize is not null
            || centerX is not null
            || interpolation is not null;
        if (needsComma && !SkipComma())
        {
            return null;
        }

        return ReadColorStops(false, true) is { } stops
            ? new CssRadialGradientValue(
                false,
                shape,
                extent,
                horizontalSize,
                verticalSize,
                centerX,
                centerY,
                stops,
                isRepeating,
                interpolation)
            : null;
    }

    // Reads the shape and its size in any order. The result is false if one of them appears twice.
    private bool ReadRadialShape(
        out CssKeywordValue? shape,
        out CssKeywordValue? extent,
        out CssValue? horizontalSize,
        out CssValue? verticalSize)
    {
        shape = null;
        extent = null;
        horizontalSize = null;
        verticalSize = null;

        // A size with two numbers counts as two parts.
        const int MaximumPartCount = 3;
        for (var i = 0; i < MaximumPartCount; i++)
        {
            if (ReadKeyword(CssValueKeyword.Circle, CssValueKeyword.Ellipse) is { } newShape)
            {
                if (shape is not null)
                {
                    return false;
                }

                shape = newShape;
            }
            else if (ReadRadialExtent() is { } newExtent)
            {
                if (extent is not null)
                {
                    return false;
                }

                extent = newExtent;
            }
            else if (ReadLengthOrPercentage(CssNumberRange.NonNegative) is { } size)
            {
                if (horizontalSize is not null)
                {
                    return false;
                }

                horizontalSize = size;
                verticalSize = ReadLengthOrPercentage(CssNumberRange.NonNegative);
                if (verticalSize is not null)
                {
                    i++;
                }
            }
            else
            {
                break;
            }
        }

        return true;
    }

    private CssKeywordValue? ReadRadialExtent()
    {
        return ReadKeyword(
            CssValueKeyword.ClosestSide,
            CssValueKeyword.ClosestCorner,
            CssValueKeyword.FarthestSide,
            CssValueKeyword.FarthestCorner);
    }

    // A circle has one radius that is not a percentage, and an ellipse has two of any kind.
    private static bool IsValidRadialShape(
        CssKeywordValue? shape,
        CssKeywordValue? extent,
        CssValue? horizontalSize,
        CssValue? verticalSize)
    {
        if (horizontalSize is null)
        {
            return true;
        }

        if (extent is not null || IsMixedSize(horizontalSize) || (verticalSize is not null && IsMixedSize(verticalSize)))
        {
            return false;
        }

        return verticalSize is null
            ? shape is not { Keyword: CssValueKeyword.Ellipse } && !IsPercentage(horizontalSize)
            : shape is not { Keyword: CssValueKeyword.Circle };
    }

    // Whether the value is a calculation with lengths and percentages.
    private static bool IsMixedSize(CssValue size)
    {
        return size is CssMathValue { Category: CssMathCategory.LengthPercentage };
    }

    // Reads "at left top". The result is false if there is an error after the word "at".
    private bool ReadCenter(out CssValue? x, out CssValue? y)
    {
        x = null;
        y = null;
        return !SkipKeyword(CssValueKeyword.At) || ReadPosition(false, false, out x, out y);
    }

    private CssRadialGradientValue? ReadPrefixedRadialGradient(bool isRepeating)
    {
        if (ReadSimplePosition(out var centerX, out var centerY) && !SkipComma())
        {
            return null;
        }

        var shape = ReadKeyword(CssValueKeyword.Circle, CssValueKeyword.Ellipse);
        var extent = ReadRadialExtent() ?? ReadKeyword(CssValueKeyword.Contain, CssValueKeyword.Cover);
        shape ??= ReadKeyword(CssValueKeyword.Circle, CssValueKeyword.Ellipse);
        CssValue? horizontalSize = null;
        CssValue? verticalSize = null;
        if (shape is null && extent is null)
        {
            horizontalSize = ReadLengthOrPercentage(CssNumberRange.NonNegative);
            if (horizontalSize is not null)
            {
                verticalSize = ReadLengthOrPercentage(CssNumberRange.NonNegative);
                if (verticalSize is null)
                {
                    return null;
                }

                SkipComma();
            }
        }
        else
        {
            SkipComma();
        }

        return ReadColorStops(false, false) is { } stops
            ? new CssRadialGradientValue(
                true,
                shape,
                extent,
                horizontalSize,
                verticalSize,
                centerX,
                centerY,
                stops,
                isRepeating,
                null)
            : null;
    }

    private CssConicGradientValue? ReadConicGradient(bool isRepeating)
    {
        if (!ReadColorInterpolation(out var interpolation))
        {
            return null;
        }

        CssValue? angle = null;
        if (SkipKeyword(CssValueKeyword.From))
        {
            angle = ReadAngle(true);
            if (angle is null)
            {
                return null;
            }
        }

        if (!ReadCenter(out var centerX, out var centerY)
            || (interpolation is null && !ReadColorInterpolation(out interpolation)))
        {
            return null;
        }

        var needsComma = angle is not null || centerX is not null || interpolation is not null;
        if (needsComma && !SkipComma())
        {
            return null;
        }

        return ReadColorStops(true, true) is { } stops
            ? new CssConicGradientValue(angle, centerX, centerY, stops, isRepeating, interpolation)
            : null;
    }

    // Reads the colors with their places. A place that lacks a color must be between two colors.
    private ImmutableArray<CssColorStop>? ReadColorStops(bool isAngular, bool supportsHints)
    {
        var stops = ImmutableArray.CreateBuilder<CssColorStop>();
        var isHint = true;
        do
        {
            var color = ReadColor();
            if (color is null && (!supportsHints || isHint))
            {
                return null;
            }

            isHint = color is null;
            var position = ReadStopPosition(isAngular);
            if (color is null && position is null)
            {
                return null;
            }

            stops.Add(new CssColorStop(color, position));
            if (color is null || position is null)
            {
                continue;
            }

            // The color stays the same up to the second position.
            if (ReadStopPosition(isAngular) is { } end)
            {
                stops.Add(new CssColorStop(color, end));
            }
        }
        while (SkipComma());

        return isHint
            ? null
            : stops.DrainToImmutable();
    }

    private CssValue? ReadStopPosition(bool isAngular)
    {
        if (!isAngular)
        {
            return ReadLengthOrPercentage(CssNumberRange.All);
        }

        return _stream.Peek().Kind switch
        {
            CssTokenKind.Dimension or CssTokenKind.Number => ReadAngle(true),
            CssTokenKind.Percentage => ReadPercentage(CssNumberRange.All),
            _ => ReadCalculation(
                CssNumberRange.All,
                CssMathOptions.Percentage,
                CssMathCategory.Angle,
                CssMathCategory.Percentage,
                CssMathCategory.AnglePercentage),
        };
    }

    private CssPointGradientValue? ReadPointGradient()
    {
        var kind = ReadKeyword(CssValueKeyword.Linear, CssValueKeyword.Radial);
        if (kind is null || !SkipComma())
        {
            return null;
        }

        var isRadial = kind.Keyword is CssValueKeyword.Radial;
        CssValue? startRadius = null;
        CssValue? endRadius = null;
        if (ReadGradientPoint(true) is not { } startX || ReadGradientPoint(false) is not { } startY || !SkipComma())
        {
            return null;
        }

        if (isRadial)
        {
            startRadius = ReadNumber(CssNumberRange.NonNegative);
            if (startRadius is null || !SkipComma())
            {
                return null;
            }
        }

        if (ReadGradientPoint(true) is not { } endX || ReadGradientPoint(false) is not { } endY)
        {
            return null;
        }

        if (isRadial)
        {
            if (!SkipComma())
            {
                return null;
            }

            endRadius = ReadNumber(CssNumberRange.NonNegative);
            if (endRadius is null)
            {
                return null;
            }
        }

        var stops = ImmutableArray.CreateBuilder<CssColorStop>();
        while (SkipComma())
        {
            if (!ReadPointGradientStop(out var stop))
            {
                return null;
            }

            stops.Add(stop);
        }

        return new CssPointGradientValue(startX, startY, startRadius, endX, endY, endRadius, stops.DrainToImmutable());
    }

    // The words for the sides are percentages here.
    private CssValue? ReadGradientPoint(bool isHorizontal)
    {
        double? percentage = PeekKeyword() switch
        {
            CssValueKeyword.Left when isHorizontal => 0,
            CssValueKeyword.Top when !isHorizontal => 0,
            CssValueKeyword.Right when isHorizontal => FullPercentage,
            CssValueKeyword.Bottom when !isHorizontal => FullPercentage,
            CssValueKeyword.Center => FullPercentage / 2,
            _ => null,
        };
        if (percentage is null)
        {
            return ReadPercentage(CssNumberRange.All) ?? ReadNumber(CssNumberRange.All);
        }

        _stream.ReadAndSkipWhiteSpace();
        return CssNumericValue.Create(percentage.Value, CssUnit.Percentage);
    }

    // Reads "from(red)", "to(red)" or "color-stop(0.5, red)".
    private bool ReadPointGradientStop(out CssColorStop stop)
    {
        stop = default;
        var function = PeekFunction();
        if (function is not (CssValueKeyword.From or CssValueKeyword.To or CssValueKeyword.ColorStop))
        {
            return false;
        }

        using (_stream.EnterBlock())
        {
            _stream.SkipWhiteSpace();
            CssValue? position;
            if (function is CssValueKeyword.ColorStop)
            {
                position = ReadNumberOrPercentage(CssNumberRange.All);
                if (position is null || !SkipComma())
                {
                    return false;
                }
            }
            else
            {
                var number = function is CssValueKeyword.From
                    ? 0
                    : 1;
                position = CssNumericValue.Create(number, CssUnit.Number);
            }

            if (PeekKeyword() is CssValueKeyword.Currentcolor || ReadColor() is not { } color || !_stream.IsAtEnd)
            {
                return false;
            }

            stop = new CssColorStop(color, position);
        }

        _stream.SkipWhiteSpace();
        return true;
    }
}
