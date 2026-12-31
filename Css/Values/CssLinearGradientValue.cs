// Copyright 2008 Apple Inc.
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Colors;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A gradient along a line, such as "linear-gradient(to right, red, blue)".
internal sealed class CssLinearGradientValue : CssGradientValue
{
    // The angle of a gradient from the top to the bottom.
    private const double DefaultAngle = 180;

    // Whether this is the old function "-webkit-linear-gradient()". The sides mean the start there,
    // and not the end. An angle of zero points to the right, and larger ones turn to the left.
    public bool IsPrefixed { get; }

    public CssValue? Angle { get; }

    // The words "left" or "right", if the angle is missing.
    public CssKeywordValue? HorizontalSide { get; }

    // The words "top" or "bottom", if the angle is missing.
    public CssKeywordValue? VerticalSide { get; }

    public CssLinearGradientValue(
        bool isPrefixed,
        CssValue? angle,
        CssKeywordValue? horizontalSide,
        CssKeywordValue? verticalSide,
        ImmutableArray<CssColorStop> stops,
        bool isRepeating,
        CssColorInterpolation? interpolation)
        : base(stops, isRepeating, interpolation)
    {
        IsPrefixed = isPrefixed;
        Angle = angle;
        HorizontalSide = horizontalSide;
        VerticalSide = verticalSide;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssLinearGradientValue(
            IsPrefixed,
            Angle?.Compute(context),
            HorizontalSide,
            VerticalSide,
            ComputeStops(context),
            IsRepeating,
            Interpolation);
    }

    public override void AppendTo(StringBuilder output)
    {
        if (IsPrefixed)
        {
            output.Append("-webkit-");
        }

        if (IsRepeating)
        {
            output.Append("repeating-");
        }

        output.Append("linear-gradient(");
        var start = output.Length;
        if (Angle is not null)
        {
            if (IsPrefixed || !IsDefaultAngle(Angle))
            {
                Angle.AppendTo(output);
            }
        }
        else if (IsPrefixed)
        {
            AppendSides(output);
        }
        else if (HorizontalSide is not null || VerticalSide is { Keyword: CssValueKeyword.Top })
        {
            output.Append("to ");
            AppendSides(output);
        }

        // Chromium does not show the color space of the old function.
        if (!IsPrefixed)
        {
            AppendInterpolation(output, start);
        }

        AppendStops(output, start);
    }

    private static bool IsDefaultAngle(CssValue angle)
    {
        return angle is CssNumericValue number && number.Number * CssUnits.GetCanonicalFactor(number.Unit) == DefaultAngle;
    }

    private void AppendSides(StringBuilder output)
    {
        HorizontalSide?.AppendTo(output);
        if (HorizontalSide is not null && VerticalSide is not null)
        {
            output.Append(' ');
        }

        VerticalSide?.AppendTo(output);
    }
}
