// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A color with calculations that depend on the element, such as "rgb(calc(1em / 1px) 0 0)", or with
// the channels of another color, such as "rgb(from red g r b)".
internal sealed class CssColorFunctionValue : CssValue
{
    private const double PercentagesPerNumber = 100;

    public CssColorSpace Space { get; }

    // The other color, if there is one.
    public CssValue? Origin { get; }

    // The word "none" stands for a missing channel. A percentage is relative to the scale of the
    // space.
    public ImmutableArray<CssValue> Channels { get; }

    // If this is null, the color is opaque, or it has the same value as the other color.
    public CssValue? Alpha { get; }

    public override bool IsIndependent => CssListValue.AreIndependent(Channels)
        && Origin is null or { IsIndependent: true }
        && Alpha is null or { IsIndependent: true };

    public CssColorFunctionValue(CssColorSpace space, CssValue? origin, ImmutableArray<CssValue> channels, CssValue? alpha)
    {
        Space = space;
        Origin = origin;
        Channels = channels;
        Alpha = alpha;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return CssColorComputer.Compute(this, context);
    }

    public override void AppendTo(StringBuilder output)
    {
        var name = CssColorSpaces.GetName(Space);
        var isPredefined = CssColorSpaces.IsPredefined(Space);
        var function = isPredefined
            ? "color"
            : name;
        output.Append(function).Append('(');
        if (Origin is not null)
        {
            output.Append("from ");
            Origin.AppendTo(output);
            output.Append(' ');
        }

        if (isPredefined)
        {
            output.Append(name).Append(' ');
        }

        for (var i = 0; i < Channels.Length; i++)
        {
            if (i > 0)
            {
                output.Append(' ');
            }

            if (Origin is null)
            {
                AppendChannel(output, i);
            }
            else
            {
                Channels[i].AppendTo(output);
            }
        }

        AppendAlpha(output);
        output.Append(')');
    }

    // A known percentage appears as a number, and every known number is within the limits of the
    // channel.
    private void AppendChannel(StringBuilder output, int index)
    {
        var channel = Channels[index];
        if (FindNumber(channel) is not { } number)
        {
            channel.AppendTo(output);
            return;
        }

        var value = number.Number;
        if (channel is CssNumericValue { IsPercentage: true } or CssMathValue { Category: CssMathCategory.Percentage })
        {
            value = value / PercentagesPerNumber * CssColorSpaces.GetScale(Space)[index];
        }

        AppendNumber(output, Limit(value, index));
    }

    private double Limit(double number, int index)
    {
        return Space switch
        {
            CssColorSpace.Rgb => double.Clamp(number, 0, CssColorSpaces.GetScale(Space)[index]),
            CssColorSpace.Hsl when index == 1 => double.Max(number, 0),
            CssColorSpace.Lch or CssColorSpace.Oklch when index == 1 => double.Max(number, 0),
            CssColorSpace.Lab or
            CssColorSpace.Lch or
            CssColorSpace.Oklab or
            CssColorSpace.Oklch when index == 0 => double.Clamp(number, 0, CssColorSpaces.GetScale(Space)[index]),
            CssColorSpace.Srgb or
            CssColorSpace.SrgbLinear or
            CssColorSpace.DisplayP3 or
            CssColorSpace.DisplayP3Linear or
            CssColorSpace.A98Rgb or
            CssColorSpace.ProphotoRgb or
            CssColorSpace.Rec2020 or
            CssColorSpace.XyzD50 or
            CssColorSpace.XyzD65 or
            CssColorSpace.Lab or
            CssColorSpace.Oklab or
            CssColorSpace.Lch or
            CssColorSpace.Oklch or
            CssColorSpace.Hsl or
            CssColorSpace.Hwb => number,
            _ => throw new InvalidOperationException("The color space is not defined."),
        };
    }

    private void AppendAlpha(StringBuilder output)
    {
        if (Alpha is null)
        {
            return;
        }

        if (Origin is not null || FindNumber(Alpha) is not { } number)
        {
            output.Append(" / ");
            Alpha.AppendTo(output);
            return;
        }

        var value = number.IsPercentage
            ? number.Number / PercentagesPerNumber
            : number.Number;
        if (value < 1)
        {
            output.Append(" / ");
            AppendNumber(output, double.Max(value, 0));
        }
    }

    // Colors have a different format for large numbers.
    private static void AppendNumber(StringBuilder output, double number)
    {
        if (double.IsFinite(number))
        {
            CssNumberFormat.AppendRounded(output, number, CssNumberFormat.UsualDigitCount);
        }
        else
        {
            CssNumericValue.AppendNumber(output, number, CssUnit.Number);
        }
    }

    // In "rgb()", a calculation that consists of one number counts as that number.
    private CssNumericValue? FindNumber(CssValue value)
    {
        return value switch
        {
            CssNumericValue number => number,
            CssMathValue { Node: CssMathNumber node } when Space is CssColorSpace.Rgb => CssNumericValue.Create(node.Number, node.Unit),
            _ => null,
        };
    }
}
