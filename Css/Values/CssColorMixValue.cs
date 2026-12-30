// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Text;
using HyperText.Css.Colors;

namespace HyperText.Css.Values;

// A mixture of two colors, such as "color-mix(in srgb, red 20%, blue)".
internal sealed class CssColorMixValue : CssValue
{
    public CssColorInterpolation Interpolation { get; }

    public CssValue First { get; }

    // If both percentages are missing, the result contains the same amount of both colors.
    public CssValue? FirstPercentage { get; }

    public CssValue Second { get; }

    public CssValue? SecondPercentage { get; }

    public override bool IsIndependent => First.IsIndependent
        && Second.IsIndependent
        && FirstPercentage is null or { IsIndependent: true }
        && SecondPercentage is null or { IsIndependent: true };

    public CssColorMixValue(
        CssColorInterpolation interpolation,
        CssValue first,
        CssValue? firstPercentage,
        CssValue second,
        CssValue? secondPercentage)
    {
        Interpolation = interpolation;
        First = first;
        FirstPercentage = firstPercentage;
        Second = second;
        SecondPercentage = secondPercentage;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return CssColorComputer.Compute(this, context);
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("color-mix(");
        if (Interpolation != CssColorInterpolation.Default)
        {
            Interpolation.AppendTo(output);
            output.Append(", ");
        }

        CssMixPercentages.AppendValues(output, First, FirstPercentage, Second, SecondPercentage);
        output.Append(')');
    }
}
