// Copyright 2008 Apple Inc.
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Colors;

namespace HyperText.Css.Values;

// An image that changes from one color to the next.
internal abstract class CssGradientValue : CssValue
{
    public ImmutableArray<CssColorStop> Stops { get; }

    // Whether the colors start again after the last one.
    public bool IsRepeating { get; }

    // If this is null, the calculation of the colors in between depends on the kind of the colors
    // in the list.
    public CssColorInterpolation? Interpolation { get; }

    protected CssGradientValue(ImmutableArray<CssColorStop> stops, bool isRepeating, CssColorInterpolation? interpolation)
    {
        Stops = stops;
        IsRepeating = isRepeating;
        Interpolation = interpolation;
    }

    protected ImmutableArray<CssColorStop> ComputeStops(CssValueContext context)
    {
        var stops = ImmutableArray.CreateBuilder<CssColorStop>(Stops.Length);
        foreach (var stop in Stops)
        {
            var color = stop.Color is null
                ? null
                : CssColorComputer.Compute(stop.Color, context);
            stops.Add(new CssColorStop(color, stop.Position?.Compute(context)));
        }

        return stops.MoveToImmutable();
    }

    // Appends the color space if it is not the usual one. The start of the arguments is necessary
    // to find out if there are others already.
    protected void AppendInterpolation(StringBuilder output, int argumentStart)
    {
        if (Interpolation is not { } interpolation || IsDefault(interpolation))
        {
            return;
        }

        if (output.Length > argumentStart)
        {
            output.Append(' ');
        }

        interpolation.AppendTo(output);
    }

    // Appends the colors and the end of the function.
    protected void AppendStops(StringBuilder output, int argumentStart)
    {
        foreach (var stop in Stops)
        {
            if (output.Length > argumentStart)
            {
                output.Append(", ");
            }

            stop.Color?.AppendTo(output);
            if (stop.Color is not null && stop.Position is not null)
            {
                output.Append(' ');
            }

            stop.Position?.AppendTo(output);
        }

        output.Append(')');
    }

    // Appends the center if it is not the middle of the box.
    protected static void AppendCenter(StringBuilder output, CssValue? x, CssValue? y, int argumentStart)
    {
        if (x is null || y is null || (IsMiddle(x) && IsMiddle(y)))
        {
            return;
        }

        if (output.Length > argumentStart)
        {
            output.Append(' ');
        }

        output.Append("at ");
        x.AppendTo(output);
        output.Append(' ');
        y.AppendTo(output);
    }

    private static bool IsMiddle(CssValue position)
    {
        return position is
            CssKeywordValue { Keyword: CssValueKeyword.Center } or
            CssNumericValue { IsPercentage: true, Number: 50 };
    }

    private bool IsDefault(CssColorInterpolation interpolation)
    {
        var defaultSpace = CssColorSpace.Srgb;
        foreach (var stop in Stops)
        {
            if (stop.Color is CssColorValue color && !CssColorSpaces.IsLegacy(color.Color.Space))
            {
                defaultSpace = CssColorSpace.Oklab;
                break;
            }
        }

        return interpolation.Space == defaultSpace;
    }
}
