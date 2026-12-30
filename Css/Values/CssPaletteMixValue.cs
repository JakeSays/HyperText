// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Text;
using HyperText.Css.Colors;

namespace HyperText.Css.Values;

// A mixture of two palettes of a color font, such as "palette-mix(in oklab, light 30%, --mine)".
internal sealed class CssPaletteMixValue : CssValue
{
    public CssColorInterpolation Interpolation { get; }

    public CssValue First { get; }

    // If both percentages are missing, the result contains the same amount of both palettes.
    public CssValue? FirstPercentage { get; }

    public CssValue Second { get; }

    public CssValue? SecondPercentage { get; }

    public CssPaletteMixValue(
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
        return new CssPaletteMixValue(
            Interpolation,
            First.Compute(context),
            FirstPercentage?.Compute(context),
            Second.Compute(context),
            SecondPercentage?.Compute(context));
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("palette-mix(");
        Interpolation.AppendTo(output);
        output.Append(", ");
        CssMixPercentages.AppendValues(output, First, FirstPercentage, Second, SecondPercentage);
        output.Append(')');
    }
}
