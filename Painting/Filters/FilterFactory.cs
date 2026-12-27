// Copyright (C) 2011 Apple Inc. All rights reserved.
// Copyright (C) 2013 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Effects;
using Std.Html.Painting.Svg;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Filters;

// Creates the calculations for the property "filter".
internal static class FilterFactory
{
    // The result is null if the property has no effect.
    public static PaintFilter? Create(SvgScene scene, EffectTarget target)
    {
        if (target.Style.Effect.Filter is not CssListValue { Values: var values })
        {
            return null;
        }

        var result = new FilterResult(null, false, null, true);
        foreach (var value in values)
        {
            switch (value)
            {
                case CssUrlValue url:
                    if (SvgScene.FindFilter(target.Element, url) is not { } element || !scene.ActiveFilters.Add(element))
                    {
                        break;
                    }

                    var reference = SvgFilterBuilder.Build(scene, target, element, result);
                    scene.ActiveFilters.Remove(element);
                    if (reference is not null)
                    {
                        result = reference;
                    }
                    else if (values.Length == 1 && target is SvgEffectTarget)
                    {
                        // An empty filter hides a shape, but it has no effect on a box of HTML.
                        return FloodFilter.CreateTransparent(null);
                    }

                    break;
                case CssFunctionValue function:
                    // Chromium does not convert the colors for a function after a filter that calculates with light.
                    result = new FilterResult(Create(function, result.GetFilter(result.IsLinear), target), result.IsLinear);
                    break;
                default:
                    throw new InvalidOperationException($"The value '{value}' is not a filter.");
            }
        }

        var filter = result.GetFilter(false);
        return filter is not null && (filter.Weight > scene.Limits.MaximumShapeCount || filter.Depth > scene.Limits.MaximumFilterDepth)
            ? null
            : filter;
    }

    private static PaintFilter Create(CssFunctionValue function, PaintFilter? input, EffectTarget target)
    {
        var argument = function.Arguments is [var value]
            ? value
            : null;
        switch (function.Name)
        {
            case CssValueKeyword.Grayscale:
                return new ColorMatrixFilter(input, FilterMatrices.CreateGrayscale(float.Min(1, FindAmount(argument))));
            case CssValueKeyword.Sepia:
                return new ColorMatrixFilter(input, FilterMatrices.CreateSepia(float.Min(1, FindAmount(argument))));
            case CssValueKeyword.Saturate:
                return new ColorMatrixFilter(input, FilterMatrices.CreateSaturation(FindAmount(argument)));
            case CssValueKeyword.Invert:
                return new ColorMatrixFilter(input, FilterMatrices.CreateInversion(float.Min(1, FindAmount(argument))));
            case CssValueKeyword.Opacity:
                return new ColorMatrixFilter(input, FilterMatrices.CreateOpacity(float.Min(1, FindAmount(argument))));
            case CssValueKeyword.Brightness:
                return new ColorMatrixFilter(input, FilterMatrices.CreateBrightness(FindAmount(argument)));
            case CssValueKeyword.Contrast:
                return new ColorMatrixFilter(input, FilterMatrices.CreateContrast(FindAmount(argument)));
            case CssValueKeyword.HueRotate:
                var angle = argument is CssNumericValue number
                    ? number.Number * CssUnits.GetCanonicalFactor(number.Unit)
                    : 0;
                return new ColorMatrixFilter(input, FilterMatrices.CreateHueRotation((float)angle));
            case CssValueKeyword.Blur:
                var deviation = argument is null
                    ? 0
                    : StyleLength.Create(argument).ToSingle(0);
                return new BlurFilter(input, new Vector2(deviation * target.FunctionScale));
            case CssValueKeyword.DropShadow:
                // In contrast to other shadows, the blur is the standard deviation. The place of the shadow is a whole number.
                var shadow = Shadow.Create(argument!, target.Style)[0];
                var offset = shadow.Offset * target.FunctionScale;
                return new ShadowFilter(
                    input,
                    new Vector2(MathF.Floor(offset.X), MathF.Floor(offset.Y)),
                    new Vector2(shadow.Blur * target.FunctionScale),
                    shadow.Color);
            default:
                throw new ArgumentException($"The function '{function.Name}' is not a filter.", nameof(function));
        }
    }

    // A number or a percentage. The default is the full effect.
    private static float FindAmount(CssValue? argument)
    {
        const float Full = 100;
        return argument switch
        {
            null => 1,
            CssNumericValue { Unit: CssUnit.Percentage } percentage => (float)percentage.Number / Full,
            CssNumericValue number => (float)number.Number,
            _ => throw new InvalidOperationException($"The value '{argument}' is not a number."),
        };
    }
}
