// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Colors;

namespace HyperText.Css.Values;

// A gradient around a point, such as "conic-gradient(from 45deg, red, blue)".
internal sealed class CssConicGradientValue : CssGradientValue
{
    public CssValue? Angle { get; }

    public CssValue? CenterX { get; }

    public CssValue? CenterY { get; }

    public CssConicGradientValue(
        CssValue? angle,
        CssValue? centerX,
        CssValue? centerY,
        ImmutableArray<CssColorStop> stops,
        bool isRepeating,
        CssColorInterpolation? interpolation)
        : base(stops, isRepeating, interpolation)
    {
        Angle = angle;
        CenterX = centerX;
        CenterY = centerY;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssConicGradientValue(
            Angle?.Compute(context),
            CenterX?.Compute(context),
            CenterY?.Compute(context),
            ComputeStops(context),
            IsRepeating,
            Interpolation);
    }

    public override void AppendTo(StringBuilder output)
    {
        if (IsRepeating)
        {
            output.Append("repeating-");
        }

        output.Append("conic-gradient(");
        var start = output.Length;
        if (Angle is not (null or CssNumericValue { Number: 0 }))
        {
            output.Append("from ");
            Angle.AppendTo(output);
        }

        AppendCenter(output, CenterX, CenterY, start);
        AppendInterpolation(output, start);
        AppendStops(output, start);
    }
}
