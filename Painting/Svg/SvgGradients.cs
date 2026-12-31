// Copyright (C) 2006 Nikolas Zimmermann <zimmermann@kde.org>
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Layout.Gradients;
using HyperText.Layout.Svg;
using HyperText.Painting.Display;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// Creates the colors of a shape from the elements "linearGradient" and "radialGradient".
internal static class SvgGradients
{
    private const string UnitsAttribute = "gradientUnits";
    private const string SpreadAttribute = "spreadMethod";
    private const float HalfPercentage = 50;
    private const float FullPercentage = 100;

    // How many stops replace a transition in another color space
    private const int StepCount = 16;

    // The rectangle is that of the shape. The result is null if the gradient does not have an
    // effect, so that another color applies.
    public static PaintFill? Create(SvgScene scene, SvgGradientElement gradient, PaintRect bounds)
    {
        var chain = SvgScene.FindChain(gradient);
        var units = chain.Find(static element => HasAttribute(element, UnitsAttribute))?.GradientUnits ?? SvgUnits.ObjectBoundingBox;
        var isRelative = units is SvgUnits.ObjectBoundingBox;
        if (isRelative && bounds.IsEmpty)
        {
            return null;
        }

        var style = scene.Styles.GetStyle(gradient).Style;
        var viewport = scene.FindViewport(gradient);
        var transform = scene.FindPaintTransform(chain);
        if (!Matrix3x2.Invert(transform, out _))
        {
            return null;
        }

        if (isRelative)
        {
            transform *= new Matrix3x2(bounds.Width, 0, 0, bounds.Height, bounds.Left, bounds.Top);
        }

        var percentageBase = isRelative
            ? Vector2.One
            : viewport;
        var reader = new SvgLengthReader(scene.Styles, gradient, style, percentageBase);
        var stops = FindStops(scene, chain, style.Shape.ColorInterpolation is CssValueKeyword.Linearrgb);
        var spread = chain.Find(static element => HasAttribute(element, SpreadAttribute))?.SpreadMethod switch
        {
            SvgSpreadMethod.Reflect => GradientSpread.Reflect,
            SvgSpreadMethod.Repeat => GradientSpread.Repeat,
            SvgSpreadMethod.Pad or null => GradientSpread.Pad,
            _ => throw new InvalidOperationException("The spread is not defined."),
        };
        GradientFill fill = gradient is SvgRadialGradientElement
            ? CreateRadial(chain, reader, stops, spread)
            : CreateLinear(chain, reader, stops, spread);
        return new TransformedFill(fill, transform);
    }

    private static bool HasAttribute(SvgElement element, string attribute)
    {
        return element.GetAttributeWithNamespace(null, attribute) is not null;
    }

    private static LinearGradientFill CreateLinear(
        List<SvgGradientElement> chain,
        SvgLengthReader reader,
        ImmutableArray<GradientStop> stops,
        GradientSpread spread)
    {
        var elements = chain.FindAll(static element => element is SvgLinearGradientElement);
        var start = new Vector2(
            Read(elements, "x1", reader, SvgAxis.Horizontal, 0),
            Read(elements, "y1", reader, SvgAxis.Vertical, 0));
        var end = new Vector2(
            Read(elements, "x2", reader, SvgAxis.Horizontal, FullPercentage),
            Read(elements, "y2", reader, SvgAxis.Vertical, 0));
        return new LinearGradientFill(start, end, stops, spread);
    }

    // The gradient starts at the focus, which is the center unless the element contains another
    // place.
    private static RadialGradientFill CreateRadial(
        List<SvgGradientElement> chain,
        SvgLengthReader reader,
        ImmutableArray<GradientStop> stops,
        GradientSpread spread)
    {
        const string FocusXAttribute = "fx";
        const string FocusYAttribute = "fy";
        var elements = chain.FindAll(static element => element is SvgRadialGradientElement);
        var center = new Vector2(
            Read(elements, "cx", reader, SvgAxis.Horizontal, HalfPercentage),
            Read(elements, "cy", reader, SvgAxis.Vertical, HalfPercentage));
        var radius = Read(elements, "r", reader, SvgAxis.Diagonal, HalfPercentage);
        var focusRadius = Read(elements, "fr", reader, SvgAxis.Diagonal, 0);
        var focus = center;
        if (elements.Exists(static element => HasAttribute(element, FocusXAttribute)))
        {
            focus.X = Read(elements, FocusXAttribute, reader, SvgAxis.Horizontal, HalfPercentage);
        }

        if (elements.Exists(static element => HasAttribute(element, FocusYAttribute)))
        {
            focus.Y = Read(elements, FocusYAttribute, reader, SvgAxis.Vertical, HalfPercentage);
        }

        return new RadialGradientFill(focus, float.Max(focusRadius, 0), center, float.Max(radius, 0), 1, stops, spread);
    }

    // The first element with the attribute decides.
    private static float Read(List<SvgGradientElement> elements, string attribute, SvgLengthReader reader, SvgAxis axis, float defaultPercentage)
    {
        var text = elements.Find(element => HasAttribute(element, attribute))?.GetAttributeWithNamespace(null, attribute);
        return reader.ReadText(text, axis, defaultPercentage);
    }

    // The colors come from the first element that has any. There are always colors at both ends.
    private static ImmutableArray<GradientStop> FindStops(SvgScene scene, List<SvgGradientElement> chain, bool isLinear)
    {
        var stops = ImmutableArray.CreateBuilder<GradientStop>();
        foreach (var element in chain)
        {
            var previousPosition = 0f;
            foreach (var child in element.Children)
            {
                if (child is SvgStopElement stop)
                {
                    previousPosition = float.Min(float.Max(previousPosition, (float)stop.Offset), 1);
                    stops.Add(new GradientStop(previousPosition, FindColor(scene.Styles.GetStyle(stop).Style)));
                }
            }

            if (stops.Count > 0)
            {
                break;
            }
        }

        if (stops.Count == 0)
        {
            stops.Add(new GradientStop(0, PaintColor.Black.WithAlpha(0)));
        }

        if (stops[0].Position > 0)
        {
            stops.Insert(0, new GradientStop(0, stops[0].Color));
        }

        if (stops[^1].Position < 1 || stops.Count == 1)
        {
            stops.Add(new GradientStop(1, stops[^1].Color));
        }

        return isLinear
            ? AddSteps(stops)
            : stops.DrainToImmutable();
    }

    private static PaintColor FindColor(ComputedStyle style)
    {
        var geometry = style.Geometry;
        return PaintColor.Create(geometry.StopColor.Resolve(style.TextColor).MultiplyAlpha(geometry.StopOpacity));
    }

    // The painter only knows transitions between the usual numbers of the screen.
    private static ImmutableArray<GradientStop> AddSteps(ImmutableArray<GradientStop>.Builder stops)
    {
        var output = ImmutableArray.CreateBuilder<GradientStop>(stops.Count * StepCount);
        output.Add(stops[0]);
        for (var i = 1; i < stops.Count; i++)
        {
            var start = stops[i - 1];
            var end = stops[i];
            for (var step = 1; step <= StepCount; step++)
            {
                var part = (float)step / StepCount;
                var channels = Vector3.Lerp(start.Color.ToLinear(), end.Color.ToLinear(), part);
                var color = PaintColor.CreateFromLinear(channels, float.Lerp(start.Color.Alpha, end.Color.Alpha, part));
                output.Add(new GradientStop(float.Lerp(start.Position, end.Position, part), color));
            }
        }

        return output.DrainToImmutable();
    }
}
