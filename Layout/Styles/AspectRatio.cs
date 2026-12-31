// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Styles;

// The ratio between the width and the height of a box, as two sizes. A ratio with a zero does not
// count.
internal static class AspectRatio
{
    public static LogicalSize? Find(CssValue value, CssWritingDirection direction)
    {
        var ratio = value switch
        {
            CssRatioValue simple => simple,
            CssListValue { Values: [_, CssRatioValue withKeyword] } => withKeyword,
            _ => null,
        };
        if (ratio is null)
        {
            return null;
        }

        var size = Approximate((float)((CssNumericValue)ratio.Width).Number, (float)((CssNumericValue)ratio.Height).Number);
        return size.IsEmpty
            ? null
            : direction.ToLogical(size);
    }

    // Finds two sizes with this ratio. The continued fraction of the ratio leads to the best
    // approximation.
    public static PhysicalSize Approximate(float width, float height)
    {
        // The golden ratio is the worst case.
        const int MaximumSteps = 16;
        const float SmallestError = 0.000001f;
        var exactWidth = LayoutUnit.FromPixels(width);
        var exactHeight = LayoutUnit.FromPixels(height);
        var exactSize = new PhysicalSize(exactWidth, exactHeight);
        if ((exactWidth.ToSingle() == width && exactHeight.ToSingle() == height) || width <= 0 || height <= 0)
        {
            return exactSize;
        }

        if (width == height)
        {
            return new PhysicalSize(LayoutUnit.FromPixels(1), LayoutUnit.FromPixels(1));
        }

        var ratio = width / height;
        var rest = ratio;
        var previousNumerator = 0L;
        var numerator = 1L;
        var previousDenominator = 1L;
        var denominator = 0L;
        for (var i = 0; i < MaximumSteps && float.IsFinite(rest); i++)
        {
            if (denominator != 0 && MathF.Abs(ratio - ((float)numerator / denominator)) < SmallestError)
            {
                break;
            }

            var integer = (long)float.Floor(rest);
            var nextNumerator = (numerator * integer) + previousNumerator;
            var nextDenominator = (denominator * integer) + previousDenominator;
            if (nextNumerator >= int.MaxValue || nextDenominator >= int.MaxValue)
            {
                break;
            }

            previousNumerator = numerator;
            previousDenominator = denominator;
            numerator = nextNumerator;
            denominator = nextDenominator;
            rest = 1 / (rest - integer);
        }

        return numerator == 0 || denominator == 0
            ? exactSize
            : new PhysicalSize(LayoutUnit.FromRawValue(numerator), LayoutUnit.FromRawValue(denominator));
    }
}
