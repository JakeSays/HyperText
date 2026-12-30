// Copyright 2011 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Layout.Grids;

// The size of a row or a column in the style: the smallest and the largest one. Each of them is a length or one of the words "auto",
// "min-content" and "max-content".
internal sealed class TrackSize
{
    public static readonly TrackSize Automatic = new(StyleLength.Auto, StyleLength.Auto);

    public StyleLength Minimum { get; }

    // This is "auto" for a share of the free space and for "fit-content()".
    public StyleLength Maximum { get; }

    // The share of the free space, such as 2 for "2fr", or null
    public float? Share { get; }

    // The argument of "fit-content()", or null
    public StyleLength? ContentLimit { get; }

    public bool IsMinimumFixed => !Minimum.IsKeyword;

    public bool IsMinimumIntrinsic => Minimum.IsKeyword;

    public bool IsMinimumAutomatic => Minimum.IsAuto;

    public bool IsMinimumMaxContent => Minimum is { IsKeyword: true, Keyword: CssValueKeyword.MaxContent };

    public bool IsMaximumFixed => Share is null && !Maximum.IsKeyword;

    public bool IsMaximumIntrinsic => Share is null && Maximum.IsKeyword;

    public bool IsMaximumAutomatic => Share is null && Maximum.IsAuto;

    public bool IsMaximumMaxContent => Maximum is { IsKeyword: true, Keyword: CssValueKeyword.MaxContent };

    // Whether the size is known before that of the content.
    public bool IsDefinite => IsMinimumFixed && IsMaximumFixed && Minimum == Maximum;

    public bool HasPercentage => ContentLimit?.HasPercentage ?? (Minimum.HasPercentage || Maximum.HasPercentage);

    private TrackSize(StyleLength minimum, StyleLength maximum, float? share = null, StyleLength? contentLimit = null)
    {
        Minimum = minimum;
        Maximum = maximum;
        Share = share;
        ContentLimit = contentLimit;
    }

    public static TrackSize Create(CssValue value)
    {
        switch (value)
        {
            case CssFunctionValue { Name: CssValueKeyword.FitContent, Arguments: [var limit] }:
                return new TrackSize(StyleLength.Auto, StyleLength.Auto, null, StyleLength.Create(limit));
            case CssFunctionValue { Name: CssValueKeyword.Minmax, Arguments: [var minimum, var maximum] }:
                return Create(minimum, maximum);
            default:
                return Create(value, value);
        }
    }

    // A percentage of a size that depends on the tracks themselves counts as "auto".
    public TrackSize RemovePercentages()
    {
        if (!HasPercentage)
        {
            return this;
        }

        if (ContentLimit is not null)
        {
            return new TrackSize(StyleLength.Auto, new StyleLength(CssValueKeyword.MaxContent));
        }

        return new TrackSize(RemovePercentage(Minimum), RemovePercentage(Maximum), Share);
    }

    private static TrackSize Create(CssValue minimum, CssValue maximum)
    {
        // A share of the free space is only possible as the largest size.
        var minimumLength = FindShare(minimum) is null
            ? StyleLength.Create(minimum)
            : StyleLength.Auto;
        return FindShare(maximum) is { } share
            ? new TrackSize(minimumLength, StyleLength.Auto, share)
            : new TrackSize(minimumLength, StyleLength.Create(maximum));
    }

    private static float? FindShare(CssValue value)
    {
        return value is CssNumericValue { Unit: CssUnit.Fraction } fraction
            ? (float)fraction.Number
            : null;
    }

    private static StyleLength RemovePercentage(StyleLength length)
    {
        return length.HasPercentage
            ? StyleLength.Auto
            : length;
    }
}
