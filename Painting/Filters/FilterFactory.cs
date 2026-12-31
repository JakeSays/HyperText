// Copyright (C) 2011 Apple Inc. All rights reserved.
// Copyright (C) 2013 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Layout.Borders;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Painting.Effects;
using HyperText.Painting.Svg;
using HyperText.Style.Values;

namespace HyperText.Painting.Filters;

// Creates the calculations for the property "filter".
internal static class FilterFactory
{
    // The result is null if the property does not have an effect. A reflection of the box counts as
    // another filter after those of the property.
    public static PaintFilter? Create(SvgPaintScene scene, EffectTarget target)
    {
        var filter = target.Style.Effect.Filter is CssListValue { Values: var values }
            ? Create(scene, target, values, new FilterResult(null, false, null, true))
            : null;
        return target is { AllowsReflection: true, BorderArea: { } area }
            ? ReflectionFactory.Create(scene, target.Style, area, filter)
            : filter;
    }

    // The same for the property "backdrop-filter", which changes everything behind the box.
    // Printers and PDF files cannot do that.
    public static Backdrop? CreateBackdrop(SvgPaintScene scene, EffectTarget target)
    {
        var effect = target.Style.Effect;
        if (effect.BackdropFilter is not CssListValue { Values: var values }
            || scene.Paper.IsPaper
            || target.Element == target.Element.Document.DocumentElement
            || target.FindBackdropTarget() is not { BorderArea: { } area } usedTarget)
        {
            return null;
        }

        // As in Chrome, the filters of the box itself also apply to what is behind it.
        var allValues = effect.Filter is CssListValue ownFilters
            ? values.AddRange(ownFilters.Values)
            : values;
        var origin = target.FilterOrigin;
        var shape = BorderShapes.GetBorder(target.Style, area.PaintRect, area.Sides).Move(-origin.X, -origin.Y);
        var filter = Create(scene, usedTarget, allValues, new FilterResult(null, false, null, true, true));
        if (filter is null || shape.IsEmpty)
        {
            return null;
        }

        // Skia only needs a copy of the pixels in another resolution if the area is limited.
        if (filter.FindBounds(shape.Rect) == shape.Rect)
        {
            return new Backdrop(filter, shape);
        }

        // Colors from outside of the box must not appear in it.
        var mirroredSource = new FilterResult(MirrorFactory.Create(shape.Rect), false, null, true, true);
        var mirroredFilter = Create(scene, usedTarget, allValues, mirroredSource);
        return new Backdrop(new OffsetFilter(mirroredFilter, default, shape.Rect), shape);
    }

    private static PaintFilter? Create(SvgPaintScene scene, EffectTarget target, ImmutableArray<CssValue> values, FilterResult source)
    {
        var result = source;
        foreach (var value in values)
        {
            switch (value)
            {
                case CssUrlValue url:
                    if (scene.References.FindFilter(target.Element, url) is not { Scene: SvgPaintScene otherScene } reference || !otherScene.ActiveFilters.Add(reference.Element))
                    {
                        break;
                    }

                    var referenceResult = SvgFilterBuilder.Build(otherScene, target, reference.Element, result);
                    otherScene.ActiveFilters.Remove(reference.Element);
                    if (referenceResult is not null)
                    {
                        result = referenceResult;
                    }
                    else if (values.Length == 1 && target is SvgEffectTarget)
                    {
                        // An empty filter hides a shape, but not a box of HTML.
                        return FloodFilter.CreateTransparent(null);
                    }

                    break;
                case CssFunctionValue function:
                    // Chromium does not convert the colors for a function after a filter that
                    // calculates with light.
                    result = new FilterResult(
                        Create(function, result.GetFilter(result.IsLinear), target),
                        result.IsLinear,
                        isPrivate: result.IsPrivate || IsPrivate(function));
                    break;
                default:
                    throw new InvalidOperationException($"The value '{value}' is not a filter.");
            }
        }

        var filter = result.GetFilter(false);
        return filter is not null && (filter.Weight > scene.Limits.MaximumSvgShapeCount || filter.Depth > scene.Limits.MaximumFilterDepth)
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
                // In contrast to other shadows, the blur is the standard deviation. The place of
                // the shadow is a whole number.
                var shadow = Shadow.Create(argument!, target.Style)[0];
                var offset = shadow.Offset * target.FunctionScale;
                return new ShadowFilter(
                    input,
                    new Vector2(MathF.Floor(offset.X), MathF.Floor(offset.Y)),
                    new Vector2(shadow.Blur * target.FunctionScale),
                    shadow.PaintColor);
            default:
                throw new ArgumentException($"The function '{function.Name}' is not a filter.", nameof(function));
        }
    }

    // Whether the function uses the color of the text, which can be that of a visited link.
    private static bool IsPrivate(CssFunctionValue function)
    {
        return function is { Name: CssValueKeyword.DropShadow, Arguments: [CssShadowValue { Color: not CssColorValue }] };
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
