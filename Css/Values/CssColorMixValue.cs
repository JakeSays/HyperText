// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Text;
using Std.Html.Css.Colors;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Values;

// A mixture of two colors, such as "color-mix(in srgb, red 20%, blue)".
internal sealed class CssColorMixValue : CssValue
{
    private const double FullPercentage = 100;
    private const double HalfPercentage = 50;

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

        var firstPercentage = FirstPercentage;
        var secondPercentage = SecondPercentage;
        if (IsHalfOrMissing(firstPercentage) && IsHalfOrMissing(secondPercentage))
        {
            firstPercentage = null;
            secondPercentage = null;
        }
        else if (firstPercentage is CssNumericValue firstNumber && secondPercentage is null)
        {
            secondPercentage = CreateRest(firstNumber);
        }
        else if (firstPercentage is null && secondPercentage is CssNumericValue secondNumber)
        {
            firstPercentage = CreateRest(secondNumber);
        }

        AppendColor(output, First, firstPercentage);
        output.Append(", ");
        AppendColor(output, Second, secondPercentage);
        output.Append(')');
    }

    private static bool IsHalfOrMissing(CssValue? percentage)
    {
        return percentage is null or CssNumericValue { Number: HalfPercentage };
    }

    private static CssNumericValue CreateRest(CssNumericValue percentage)
    {
        return CssNumericValue.Create(FullPercentage - percentage.Number, CssUnit.Percentage);
    }

    private static void AppendColor(StringBuilder output, CssValue color, CssValue? percentage)
    {
        color.AppendTo(output);
        if (percentage is not null)
        {
            output.Append(' ');
            percentage.AppendTo(output);
        }
    }
}
