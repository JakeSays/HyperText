// Copyright 2008 Apple Inc.
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Colors;

namespace HyperText.Css.Values;

// A gradient from a point in all directions, such as "radial-gradient(circle at left, red, blue)".
internal sealed class CssRadialGradientValue : CssGradientValue
{
    // Whether this is the old function "-webkit-radial-gradient()".
    public bool IsPrefixed { get; }

    // The words "circle" or "ellipse". If this is null, the shape follows from the size.
    public CssKeywordValue? Shape { get; }

    // The place in the box that the gradient ends at, such as "closest-side".
    public CssKeywordValue? Extent { get; }

    // The radius of the circle, or the horizontal one of the ellipse.
    public CssValue? HorizontalSize { get; }

    public CssValue? VerticalSize { get; }

    public CssValue? CenterX { get; }

    public CssValue? CenterY { get; }

    public CssRadialGradientValue(
        bool isPrefixed,
        CssKeywordValue? shape,
        CssKeywordValue? extent,
        CssValue? horizontalSize,
        CssValue? verticalSize,
        CssValue? centerX,
        CssValue? centerY,
        ImmutableArray<CssColorStop> stops,
        bool isRepeating,
        CssColorInterpolation? interpolation)
        : base(stops, isRepeating, interpolation)
    {
        IsPrefixed = isPrefixed;
        Shape = shape;
        Extent = extent;
        HorizontalSize = horizontalSize;
        VerticalSize = verticalSize;
        CenterX = centerX;
        CenterY = centerY;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssRadialGradientValue(
            IsPrefixed,
            Shape,
            Extent,
            HorizontalSize?.Compute(context),
            VerticalSize?.Compute(context),
            CenterX?.Compute(context),
            CenterY?.Compute(context),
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

        output.Append("radial-gradient(");
        var start = output.Length;
        if (IsPrefixed)
        {
            AppendPrefixed(output);
        }
        else
        {
            AppendShape(output);
            AppendCenter(output, CenterX, CenterY, start);
        }

        AppendInterpolation(output, start);
        AppendStops(output, start);
    }

    private void AppendPrefixed(StringBuilder output)
    {
        if (CenterX is null || CenterY is null)
        {
            output.Append("center");
        }
        else
        {
            CenterX.AppendTo(output);
            output.Append(' ');
            CenterY.AppendTo(output);
        }

        if (Shape is not null || Extent is not null)
        {
            var shape = Shape?.Keyword ?? CssValueKeyword.Ellipse;
            var extent = Extent?.Keyword ?? CssValueKeyword.Cover;
            output.Append(", ").Append(CssValueKeywords.GetText(shape)).Append(' ').Append(CssValueKeywords.GetText(extent));
        }
        else if (HorizontalSize is not null && VerticalSize is not null)
        {
            output.Append(", ");
            AppendSize(output, HorizontalSize);
        }
    }

    private void AppendShape(StringBuilder output)
    {
        // With one length it must be a circle, and with two an ellipse.
        var isCircle = Shape is { Keyword: CssValueKeyword.Circle } && HorizontalSize is null;
        if (isCircle)
        {
            output.Append("circle");
        }

        if (Extent is not null and not { Keyword: CssValueKeyword.FarthestCorner })
        {
            if (isCircle)
            {
                output.Append(' ');
            }

            Extent.AppendTo(output);
        }
        else if (HorizontalSize is not null)
        {
            AppendSize(output, HorizontalSize);
        }
    }

    private void AppendSize(StringBuilder output, CssValue horizontalSize)
    {
        horizontalSize.AppendTo(output);
        if (VerticalSize is not null)
        {
            output.Append(' ');
            VerticalSize.AppendTo(output);
        }
    }
}
