// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Linq;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Dom.Svg;
using HyperText.Layout.Svg;
using HyperText.Painting.Display;

namespace HyperText.Painting.Svg;

// Finds the colors for the properties "fill" and "stroke".
internal sealed class SvgFillFactory
{
    private readonly SvgPaintScene _scene;

    public SvgFillFactory(SvgPaintScene scene)
    {
        _scene = scene;
    }

    // The matrix is for a shape that is drawn with other coordinates than its own. The result is
    // null if there is nothing to draw.
    public SvgFill? Create(SvgNode node, CssValue paint, float opacity, SvgPaintContext context, Matrix3x2? additionalTransform = null)
    {
        if (SvgContextPaints.Resolve(node, paint, context.Paints) is not { } source)
        {
            return null;
        }

        var value = source.Value;
        if (value is CssUrlValue or CssListValue { Values: [CssUrlValue, ..] })
        {
            var url = value as CssUrlValue ?? (CssUrlValue)((CssListValue)value).Values[0];
            if (CreateFromElement(source.Node, url, context.IsMask) is { } fill)
            {
                var transform = additionalTransform ?? Matrix3x2.Identity;
                if (paint is CssKeywordValue && context.Paints is { } paints && Matrix3x2.Invert(paints.Transform, out var inverse))
                {
                    transform = inverse * transform;
                }

                // Chromium rounds the opacity to a byte here.
                var roundedOpacity = MathF.Round(opacity * byte.MaxValue, MidpointRounding.AwayFromZero) / byte.MaxValue;
                var usedFill = transform.IsIdentity
                    ? fill
                    : new TransformedFill(fill, transform);
                return new SvgFill(ConvertForMask(usedFill, node, context), roundedOpacity);
            }

            value = value is CssListValue { Values: [_, var fallback] }
                ? fallback
                : CssKeywordValue.Create(CssValueKeyword.None);
        }

        if (SvgPaints.IsNone(value))
        {
            return null;
        }

        var textColor = source.Node.Style.TextColor;
        var color = PaintColor.Create(CssColorComputer.FindColor(value, textColor) ?? textColor);
        return new SvgFill(ConvertForMask(new SolidFill(color.WithAlpha(color.Alpha * opacity)), node, context), 1);
    }

    private PaintFill? CreateFromElement(SvgNode node, CssUrlValue url, bool isMask)
    {
        if (_scene.References.FindElement<SvgGradientElement>(node.Element, url) is { } gradient)
        {
            return SvgGradients.Create(gradient.Scene, gradient.Element, node.FillBounds ?? default);
        }

        return _scene.References.FindResource<SvgPatternElement>(node.Element, url) is { Scene: SvgPaintScene scene } pattern
            ? scene.Patterns.GetFill(pattern.Element, node.FillBounds ?? default, isMask)
            : null;
    }

    // The brightness of a mask is its opacity. With "color-interpolation: linearRGB", this is the
    // amount of light.
    private static PaintFill ConvertForMask(PaintFill fill, SvgNode node, SvgPaintContext context)
    {
        return context.IsMask && node.Style.Shape.ColorInterpolation is CssValueKeyword.Linearrgb
            ? ToLinear(fill)
            : fill;
    }

    private static PaintFill ToLinear(PaintFill fill)
    {
        return fill switch
        {
            SolidFill solid => new SolidFill(ToLinear(solid.Color)),
            TransformedFill transformed => new TransformedFill(ToLinear(transformed.Fill), transformed.Matrix),
            GradientFill gradient => gradient.WithStops([.. gradient.Stops.Select(static stop => new GradientStop(stop.Position, ToLinear(stop.Color)))]),
            _ => fill,
        };
    }

    private static PaintColor ToLinear(PaintColor color)
    {
        return new PaintColor(color.ToLinear(), color.Alpha);
    }
}
