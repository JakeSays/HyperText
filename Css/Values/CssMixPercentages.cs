// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// The text of a mixture of two values. The percentages are only visible if the two amounts differ.
internal static class CssMixPercentages
{
    private const double FullPercentage = 100;
    private const double HalfPercentage = 50;

    public static void AppendValues(StringBuilder output, CssValue first, CssValue? firstPercentage, CssValue second, CssValue? secondPercentage)
    {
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

        AppendValue(output, first, firstPercentage);
        output.Append(", ");
        AppendValue(output, second, secondPercentage);
    }

    private static bool IsHalfOrMissing(CssValue? percentage)
    {
        return percentage is null or CssNumericValue { Number: HalfPercentage };
    }

    private static CssNumericValue CreateRest(CssNumericValue percentage)
    {
        return CssNumericValue.Create(FullPercentage - percentage.Number, CssUnit.Percentage);
    }

    private static void AppendValue(StringBuilder output, CssValue value, CssValue? percentage)
    {
        value.AppendTo(output);
        if (percentage is not null)
        {
            output.Append(' ');
            percentage.AppendTo(output);
        }
    }
}
