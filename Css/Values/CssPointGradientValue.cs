// Copyright 2008 Apple Inc.
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using System.Text;

namespace HyperText.Css.Values;

// The oldest form of a gradient: "-webkit-gradient(linear, 0% 0%, 0% 100%, from(red), to(blue))". It is between two points or
// between two circles. All numbers are pixels or percentages.
internal sealed class CssPointGradientValue : CssGradientValue
{
    public CssValue StartX { get; }

    public CssValue StartY { get; }

    // The radius of the circle at the start. A linear gradient does not have one.
    public CssValue? StartRadius { get; }

    public CssValue EndX { get; }

    public CssValue EndY { get; }

    public CssValue? EndRadius { get; }

    public CssPointGradientValue(
        CssValue startX,
        CssValue startY,
        CssValue? startRadius,
        CssValue endX,
        CssValue endY,
        CssValue? endRadius,
        ImmutableArray<CssColorStop> stops)
        : base(stops, false, null)
    {
        StartX = startX;
        StartY = startY;
        StartRadius = startRadius;
        EndX = endX;
        EndY = endY;
        EndRadius = endRadius;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssPointGradientValue(
            StartX.Compute(context),
            StartY.Compute(context),
            StartRadius?.Compute(context),
            EndX.Compute(context),
            EndY.Compute(context),
            EndRadius?.Compute(context),
            ComputeStops(context));
    }

    public override void AppendTo(StringBuilder output)
    {
        var start = StartRadius is null
            ? "-webkit-gradient(linear, "
            : "-webkit-gradient(radial, ";
        output.Append(start);
        AppendPoint(output, StartX, StartY, StartRadius);
        output.Append(", ");
        AppendPoint(output, EndX, EndY, EndRadius);
        foreach (var stop in Stops)
        {
            output.Append(", ");
            AppendStop(output, stop);
        }

        output.Append(')');
    }

    private static void AppendPoint(StringBuilder output, CssValue x, CssValue y, CssValue? radius)
    {
        x.AppendTo(output);
        output.Append(' ');
        y.AppendTo(output);
        if (radius is not null)
        {
            output.Append(", ");
            radius.AppendTo(output);
        }
    }

    private static void AppendStop(StringBuilder output, CssColorStop stop)
    {
        var position = stop.Position switch
        {
            CssNumericValue number => number.Number,
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
        switch (position)
        {
            case 0:
                output.Append("from(");
                break;
            case 1:
                output.Append("to(");
                break;
            default:
                output.Append("color-stop(");
                stop.Position?.AppendTo(output);
                output.Append(", ");
                break;
        }

        stop.Color?.AppendTo(output);
        output.Append(')');
    }
}
