// Copyright (C) 2009 Dirk Schulze <krit@webkit.org>
// Copyright (C) 2010, 2012 Renata Hodovan <reni@inf.u-szeged.hu>
// Copyright (C) 2011 University of Szeged
// Copyright (C) 2012 Apple Inc. All rights reserved.
// Copyright (C) 2013 Google Inc. All rights reserved.
// Copyright 2014 The Chromium Authors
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
using HyperText.Layout.Svg;
using HyperText.Painting.Display;
using HyperText.Painting.Effects;
using HyperText.Painting.Images;
using HyperText.Painting.Svg;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Filters;

// Turns the content of the element "filter" into calculations.
internal sealed class SvgFilterBuilder
{
    private const string SourceGraphicName = "SourceGraphic";
    private const string SourceAlphaName = "SourceAlpha";
    private const float FullSize = 100;

    private readonly SvgPaintScene _scene;
    private readonly EffectTarget _target;
    private readonly SvgFilterElement _element;

    // The area of the whole filter in CSS pixels
    private readonly PaintRect _region;
    private readonly FilterResult _source;
    private readonly Dictionary<string, FilterResult> _results = new(StringComparer.Ordinal);
    private FilterResult? _lastResult;

    private bool HasRelativeUnits => _element.PrimitiveUnits is SvgUnits.ObjectBoundingBox;

    private SvgFilterBuilder(SvgPaintScene scene, EffectTarget target, SvgFilterElement element, FilterResult source)
    {
        _scene = scene;
        _target = target;
        _element = element;
        _source = source;
        const float DefaultPosition = -10;
        const float DefaultSize = 120;
        _region = scene.FindRectangle(
            element,
            element.FilterUnits,
            target.FilterBox,
            FindText(element, "x"),
            FindText(element, "y"),
            FindText(element, "width"),
            FindText(element, "height"),
            DefaultPosition,
            DefaultSize,
            target.FilterViewport);
    }

    // The result is null if the filter does not contain anything. The source is the element itself,
    // or the result of the functions before this filter.
    public static FilterResult? Build(SvgPaintScene scene, EffectTarget target, SvgFilterElement element, FilterResult source)
    {
        var builder = new SvgFilterBuilder(scene, target, element, source);
        return builder._region.IsEmpty
            ? null
            : builder.Build();
    }

    private static string? FindText(SvgElement element, string attribute)
    {
        return element.GetAttributeWithNamespace(null, attribute);
    }

    private FilterResult? Build()
    {
        var alpha = new ColorMatrixFilter(_source.GetFilter(_source.IsLinear), FilterMatrices.Alpha);
        _results.Add(SourceGraphicName, _source);
        _results.Add(SourceAlphaName, new FilterResult(alpha, _source.IsLinear, null, true, _source.IsPrivate));
        foreach (var child in _element.Children)
        {
            if (child is not SvgFilterPrimitiveElement primitive || Create(primitive) is not { } result)
            {
                continue;
            }

            var name = primitive.ResultName;
            if (name is SourceGraphicName or SourceAlphaName)
            {
                continue;
            }

            _lastResult = result;
            if (name.Length > 0)
            {
                _results[name] = result;
            }
        }

        return _lastResult;
    }

    // If the name is missing, the input is the result before this element.
    private FilterResult FindInput(string name)
    {
        return _results.GetValueOrDefault(name) ?? _lastResult ?? _source;
    }

    // The result is null for an element that does not have any effect.
    private FilterResult? Create(SvgFilterPrimitiveElement element)
    {
        var style = _scene.Styles.GetStyle(element).Style;
        var isLinear = IsLinear(element, style);
        switch (element)
        {
            case SvgFilterBlendElement blend:
                return CreateBlend(blend, FindInput(blend.Input1), FindInput(blend.Input2), isLinear);
            case SvgFilterColorMatrixElement colors:
                return Create(
                    element,
                    FindInput(colors.Input1),
                    isLinear,
                    (filter, area) => new ColorMatrixFilter(filter, FindMatrix(colors), area));
            case SvgFilterComponentTransferElement transfer:
                return Create(element, FindInput(transfer.Input1), isLinear, (filter, area) => CreateTable(transfer, filter, area));
            case SvgFilterCompositeElement composite:
                return CreateComposite(composite, FindInput(composite.Input1), FindInput(composite.Input2), isLinear);
            case SvgFilterConvolveMatrixElement convolution:
                return Create(element, FindInput(convolution.Input1), isLinear, (filter, area) => CreateConvolution(convolution, filter, area));
            case SvgFilterDisplacementMapElement displacement:
                return CreateDisplacement(displacement, FindInput(displacement.Input1), FindInput(displacement.Input2), isLinear);
            case SvgFilterGaussianBlurElement blur:
                var blurDeviation = Scale(Vector2.Max(CreateVector(blur.StandardDeviationX, blur.StandardDeviationY), Vector2.Zero));
                return Create(element, FindInput(blur.Input1), isLinear, (filter, area) => new BlurFilter(filter, blurDeviation, area));
            case SvgFilterMorphologyElement morphology:
                var radius = Scale(CreateVector(morphology.RadiusX, morphology.RadiusY));
                var isDilation = morphology.Operator is SvgMorphologyOperator.Dilate;
                return Create(
                    element,
                    FindInput(morphology.Input1),
                    isLinear,
                    (filter, area) => new MorphologyFilter(filter, radius, isDilation, area));
            case SvgFilterOffsetElement offset:
                var distance = Scale(CreateVector(offset.OffsetX, offset.OffsetY));
                return Create(element, FindInput(offset.Input1), isLinear, (filter, area) => new OffsetFilter(filter, distance, area));
            case SvgFilterMergeElement merge:
                return CreateMerge(merge, isLinear);
            case SvgFilterTileElement tile:
                return CreateTile(tile, FindInput(tile.Input1), isLinear);
            case SvgFilterTurbulenceElement turbulence:
                return CreateTurbulence(turbulence, isLinear);
            case SvgFilterImageElement image:
                return CreateImage(image);
            case SvgFilterDropShadowElement or SvgFilterFloodElement or SvgFilterDiffuseLightingElement or SvgFilterSpecularLightingElement
                when !SvgScene.IsRendered(element):
                // The color of an element that is not displayed is unknown in Chromium.
                return null;
            case SvgFilterDropShadowElement shadow:
                return CreateShadow(shadow, FindInput(shadow.Input1), style, isLinear);
            case SvgFilterFloodElement:
                var color = FindColor(style.Geometry.FloodColor, style);
                var isPrivate = style.Geometry.FloodColor.Expression is not null;
                var subregion = FindSubregion(element, []);
                var flood = new FloodFilter(color.WithAlpha(color.Alpha * style.Geometry.FloodOpacity), FindArea(subregion));
                return new FilterResult(flood, false, subregion, false, isPrivate);
            case SvgFilterDiffuseLightingElement lighting:
                return CreateLighting(
                    element,
                    FindInput(lighting.Input1),
                    style,
                    (float)lighting.SurfaceScale,
                    float.Max(0, (float)lighting.DiffuseConstant),
                    null,
                    isLinear);
            case SvgFilterSpecularLightingElement lighting:
                return CreateSpecularLighting(lighting, style, isLinear);
            default:
                throw new ArgumentException($"The element {element.GetType().Name} is not defined.", nameof(element));
        }
    }

    // Whether an element calculates with the light instead of the usual colors. As in Chromium,
    // only attributes count if the element is not displayed, and the usual colors are the default
    // then.
    private bool IsLinear(SvgFilterPrimitiveElement element, ComputedStyle style)
    {
        const string Attribute = "color-interpolation-filters";
        const string LinearValue = "linearRGB";
        if (SvgScene.IsRendered(element))
        {
            return style.Shape.ColorInterpolationFilters is not CssValueKeyword.Srgb;
        }

        var value = FindText(element, Attribute) ?? FindText(_element, Attribute);
        return value is not null && value.AsSpan().Trim().Equals(LinearValue, StringComparison.OrdinalIgnoreCase);
    }

    private FilterResult Create(
        SvgFilterPrimitiveElement element,
        FilterResult input,
        bool isLinear,
        Func<PaintFilter?, PaintRect?, PaintFilter?> createFilter)
    {
        var subregion = FindSubregion(element, [input]);
        var filter = createFilter(input.GetFilter(isLinear), FindArea(subregion));
        return new FilterResult(filter, isLinear, subregion, false, input.IsPrivate);
    }

    // The area of an element. By default, it covers the areas of all inputs.
    private PaintRect FindSubregion(SvgFilterPrimitiveElement element, ImmutableArray<FilterResult> inputs)
    {
        var region = inputs.IsEmpty || element is SvgFilterTileElement
            ? _region
            : default;
        foreach (var input in inputs)
        {
            region = input is { IsSource: false, Subregion: { } subregion }
                ? region.Unite(subregion)
                : _region;
            if (region == _region)
            {
                break;
            }
        }

        var x = FindText(element, "x");
        var y = FindText(element, "y");
        var width = FindText(element, "width");
        var height = FindText(element, "height");
        var rect = _scene.FindRectangle(
            element,
            _element.PrimitiveUnits,
            _target.FilterBox,
            x,
            y,
            width,
            height,
            0,
            FullSize,
            _target.FilterViewport);

        // Each missing attribute has the value of the whole area.
        var usedLeft = x is null
            ? region.Left
            : rect.Left;
        var usedTop = y is null
            ? region.Top
            : rect.Top;
        var usedWidth = width is null
            ? region.Width
            : rect.Width;
        var usedHeight = height is null
            ? region.Height
            : rect.Height;
        return PaintRect.FromSize(usedLeft, usedTop, usedWidth, usedHeight);
    }

    // The visible part of the area, in the coordinates of the layer
    private PaintRect FindArea(PaintRect subregion)
    {
        return Scale(subregion.Intersect(_region));
    }

    private PaintRect Scale(PaintRect rect)
    {
        var scale = _target.FilterScale;
        return new PaintRect(rect.Left * scale, rect.Top * scale, rect.Right * scale, rect.Bottom * scale);
    }

    // Lengths can relate to the size of the element.
    private Vector2 Scale(Vector2 lengths)
    {
        var size = HasRelativeUnits
            ? _target.FilterBox.Size
            : Vector2.One;
        return lengths * size * _target.FilterScale;
    }

    private Vector3 FindPlace(double x, double y, double z)
    {
        var point = new Vector3((float)x, (float)y, (float)z);
        if (HasRelativeUnits)
        {
            var box = _target.FilterBox;
            point = (point * new Vector3(box.Size, MathF.Sqrt(box.Size.LengthSquared() / 2))) + new Vector3(box.TopLeft, 0);
        }

        return point * _target.FilterScale;
    }

    private static Vector2 CreateVector(double x, double y)
    {
        return new Vector2((float)x, (float)y);
    }

    // The color in the units of the calculation
    private static PaintColor FindColor(StyleColor color, ComputedStyle style, bool isLinear = false)
    {
        var usedColor = PaintColor.Create(style.Resolve(color));
        return isLinear
            ? new PaintColor(usedColor.ToLinear(), usedColor.Alpha)
            : usedColor;
    }

    private FilterResult CreateBlend(SvgFilterBlendElement element, FilterResult foreground, FilterResult background, bool isLinear)
    {
        var mode = element.Mode switch
        {
            SvgBlendMode.Normal => PaintBlendMode.Normal,
            SvgBlendMode.Multiply => PaintBlendMode.Multiply,
            SvgBlendMode.Screen => PaintBlendMode.Screen,
            SvgBlendMode.Darken => PaintBlendMode.Darken,
            SvgBlendMode.Lighten => PaintBlendMode.Lighten,
            SvgBlendMode.Overlay => PaintBlendMode.Overlay,
            SvgBlendMode.ColorDodge => PaintBlendMode.ColorDodge,
            SvgBlendMode.ColorBurn => PaintBlendMode.ColorBurn,
            SvgBlendMode.HardLight => PaintBlendMode.HardLight,
            SvgBlendMode.SoftLight => PaintBlendMode.SoftLight,
            SvgBlendMode.Difference => PaintBlendMode.Difference,
            SvgBlendMode.Exclusion => PaintBlendMode.Exclusion,
            SvgBlendMode.Hue => PaintBlendMode.Hue,
            SvgBlendMode.Saturation => PaintBlendMode.Saturation,
            SvgBlendMode.Color => PaintBlendMode.Color,
            SvgBlendMode.Luminosity => PaintBlendMode.Luminosity,
            _ => throw new ArgumentException("The mode of the element is not defined.", nameof(element)),
        };
        return CreateBlend(element, foreground, background, mode, isLinear);
    }

    private FilterResult CreateBlend(
        SvgFilterPrimitiveElement element,
        FilterResult foreground,
        FilterResult background,
        PaintBlendMode mode,
        bool isLinear)
    {
        var subregion = FindSubregion(element, [foreground, background]);
        var filter = new BlendFilter(foreground.GetFilter(isLinear), background.GetFilter(isLinear), mode, FindArea(subregion));
        return new FilterResult(filter, isLinear, subregion, false, foreground.IsPrivate || background.IsPrivate);
    }

    private FilterResult CreateComposite(SvgFilterCompositeElement element, FilterResult foreground, FilterResult background, bool isLinear)
    {
        switch (element.Operator)
        {
            case SvgCompositeOperator.Over:
                return CreateBlend(element, foreground, background, PaintBlendMode.Normal, isLinear);
            case SvgCompositeOperator.In:
                return CreateBlend(element, foreground, background, PaintBlendMode.SourceIn, isLinear);
            case SvgCompositeOperator.Out:
                return CreateBlend(element, foreground, background, PaintBlendMode.SourceOut, isLinear);
            case SvgCompositeOperator.Atop:
                return CreateBlend(element, foreground, background, PaintBlendMode.SourceAtop, isLinear);
            case SvgCompositeOperator.Xor:
                return CreateBlend(element, foreground, background, PaintBlendMode.ExclusiveOr, isLinear);
            case SvgCompositeOperator.Lighter:
                return CreateBlend(element, foreground, background, PaintBlendMode.Add, isLinear);
            case SvgCompositeOperator.Arithmetic:
                var subregion = FindSubregion(element, [foreground, background]);
                var area = FindArea(subregion);
                var factors = new Vector4((float)element.K1, (float)element.K2, (float)element.K3, (float)element.K4);
                var first = foreground.GetFilter(isLinear, true);
                var second = background.GetFilter(isLinear, true);
                return new FilterResult(
                    new ArithmeticFilter(first, second, factors, true, area),
                    isLinear,
                    subregion,
                    false,
                    foreground.IsPrivate || background.IsPrivate,
                    new ArithmeticFilter(first, second, factors, false, area));
            default:
                throw new ArgumentException("The operator of the element is not defined.", nameof(element));
        }
    }

    // A wrong number of values does not have any effect.
    private static ImmutableArray<float> FindMatrix(SvgFilterColorMatrixElement element)
    {
        var values = element.Values;
        return element.Type switch
        {
            SvgColorMatrixKind.Matrix => values.Length == FilterMatrices.Identity.Length
                ? ImmutableArray.CreateRange(values, static value => (float)value)
                : FilterMatrices.Identity,
            SvgColorMatrixKind.Saturate => values.Length == 1
                ? FilterMatrices.CreateSaturation((float)values[0])
                : FilterMatrices.Identity,
            SvgColorMatrixKind.HueRotate => values.Length == 1
                ? FilterMatrices.CreateHueRotation((float)values[0])
                : FilterMatrices.Identity,
            SvgColorMatrixKind.LuminanceToAlpha => FilterMatrices.LuminanceToAlpha,
            _ => throw new ArgumentException("The type of the element is not defined.", nameof(element)),
        };
    }

    // If there are several functions for the same channel, the last one counts.
    private static ColorTableFilter CreateTable(SvgFilterComponentTransferElement element, PaintFilter? input, PaintRect? area)
    {
        SvgTransferFunctionElement? red = null;
        SvgTransferFunctionElement? green = null;
        SvgTransferFunctionElement? blue = null;
        SvgTransferFunctionElement? alpha = null;
        foreach (var child in element.Children)
        {
            switch (child)
            {
                case SvgFilterRedFunctionElement function:
                    red = function;
                    break;
                case SvgFilterGreenFunctionElement function:
                    green = function;
                    break;
                case SvgFilterBlueFunctionElement function:
                    blue = function;
                    break;
                case SvgFilterAlphaFunctionElement function:
                    alpha = function;
                    break;
            }
        }

        return new ColorTableFilter(
            input,
            TransferFunctions.CreateTable(red),
            TransferFunctions.CreateTable(green),
            TransferFunctions.CreateTable(blue),
            TransferFunctions.CreateTable(alpha),
            area);
    }

    private static PaintFilter CreateConvolution(SvgFilterConvolveMatrixElement element, PaintFilter? input, PaintRect? area)
    {
        var width = element.OrderX;
        var height = element.OrderY;
        var kernel = element.KernelMatrix;
        var targetX = FindText(element, "targetX") is null
            ? width / 2
            : element.TargetX;
        var targetY = FindText(element, "targetY") is null
            ? height / 2
            : element.TargetY;
        var isValid = width > 0
            && height > 0
            && (long)width * height == kernel.Length
            && targetX >= 0
            && targetX < width
            && targetY >= 0
            && targetY < height;
        if (!isValid)
        {
            return FloodFilter.CreateTransparent(area);
        }

        var divisor = FindText(element, "divisor") is null
            ? 0
            : (float)element.Divisor;
        var sum = 0f;
        var reversedKernel = ImmutableArray.CreateBuilder<float>(kernel.Length);
        for (var i = kernel.Length; i >= 1; i--)
        {
            reversedKernel.Add((float)kernel[i - 1]);
            sum += (float)kernel[i - 1];
        }

        if (divisor == 0)
        {
            divisor = sum == 0
                ? 1
                : sum;
        }

        return new ConvolutionFilter(
            input,
            width,
            height,
            reversedKernel.MoveToImmutable(),
            1 / divisor,
            (float)element.Bias * byte.MaxValue,
            targetX,
            targetY,
            element.EdgeMode,
            element.PreservesAlpha,
            area);
    }

    // The color of a visited link or another private color must not have an influence on the size
    // of anything.
    private FilterResult CreateDisplacement(SvgFilterDisplacementMapElement element, FilterResult input, FilterResult displacement, bool isLinear)
    {
        var subregion = FindSubregion(element, [input, displacement]);
        var filter = displacement.IsPrivate
            ? input.GetFilter(isLinear)
            : new DisplacementFilter(
                input.GetFilter(isLinear),
                displacement.GetFilter(isLinear),
                element.HorizontalChannel,
                element.VerticalChannel,
                Scale(new Vector2((float)element.Scale)).X,
                FindArea(subregion));
        return new FilterResult(filter, isLinear, subregion, false, input.IsPrivate || displacement.IsPrivate);
    }

    private FilterResult CreateShadow(SvgFilterDropShadowElement element, FilterResult input, ComputedStyle style, bool isLinear)
    {
        var subregion = FindSubregion(element, [input]);
        var color = FindColor(style.Geometry.FloodColor, style, isLinear);
        var filter = new ShadowFilter(
            input.GetFilter(isLinear),
            Scale(CreateVector(element.OffsetX, element.OffsetY)),
            Scale(Vector2.Max(CreateVector(element.StandardDeviationX, element.StandardDeviationY), Vector2.Zero)),
            color.WithAlpha(color.Alpha * style.Geometry.FloodOpacity),
            FindArea(subregion));
        var isPrivate = input.IsPrivate || style.Geometry.FloodColor.Expression is not null;
        return new FilterResult(filter, isLinear, subregion, false, isPrivate);
    }

    // If the constant is missing, Chromium treats the surface as dull.
    private FilterResult CreateSpecularLighting(SvgFilterSpecularLightingElement element, ComputedStyle style, bool isLinear)
    {
        const float MaximumShininess = 128;
        var reflection = float.Max(0, (float)element.SpecularConstant);
        float? shininess = reflection > 0
            ? float.Clamp((float)element.SpecularExponent, 1, MaximumShininess)
            : null;
        return CreateLighting(element, FindInput(element.Input1), style, (float)element.SurfaceScale, reflection, shininess, isLinear);
    }

    private FilterResult CreateLighting(
        SvgFilterPrimitiveElement element,
        FilterResult input,
        ComputedStyle style,
        float surfaceScale,
        float reflection,
        float? shininess,
        bool isLinear)
    {
        var subregion = FindSubregion(element, [input]);
        var area = FindArea(subregion);
        var isPrivate = input.IsPrivate || style.Geometry.LightingColor.Expression is not null;
        if (FindLightSource(element) is not { } source)
        {
            return new FilterResult(FloodFilter.CreateTransparent(area), isLinear, subregion, false, isPrivate);
        }

        var color = FindColor(style.Geometry.LightingColor, style, isLinear);
        var filter = new LightingFilter(input.GetFilter(isLinear), source, color, surfaceScale, reflection, shininess, area);
        return new FilterResult(filter, isLinear, subregion, false, isPrivate);
    }

    private LightSource? FindLightSource(SvgFilterPrimitiveElement element)
    {
        foreach (var child in element.Children)
        {
            switch (child)
            {
                case SvgFilterDistantLightElement light:
                    return LightSource.CreateDistant((float)light.Azimuth, (float)light.Elevation);
                case SvgFilterPointLightElement light:
                    return LightSource.CreatePoint(FindPlace(light.X, light.Y, light.Z));
                case SvgFilterSpotLightElement light:
                    return LightSource.CreateSpot(
                        FindPlace(light.X, light.Y, light.Z),
                        FindPlace(light.PointsAtX, light.PointsAtY, light.PointsAtZ),
                        (float)light.SpecularExponent,
                        (float)light.LimitingConeAngle);
            }
        }

        return null;
    }

    private FilterResult CreateMerge(SvgFilterMergeElement element, bool isLinear)
    {
        var inputs = ImmutableArray.CreateBuilder<FilterResult>();
        var isPrivate = false;
        foreach (var child in element.Children)
        {
            if (child is SvgFilterMergeNodeElement node)
            {
                var input = FindInput(node.Input1);
                inputs.Add(input);
                isPrivate |= input.IsPrivate;
            }
        }

        var results = inputs.DrainToImmutable();
        var subregion = FindSubregion(element, results);
        var filter = new MergeFilter(
            ImmutableArray.CreateRange(results, static (result, isLinear) => result.GetFilter(isLinear), isLinear),
            FindArea(subregion));
        return new FilterResult(filter, isLinear, subregion, false, isPrivate);
    }

    // As in Chromium, the pixels of the element itself do not repeat if the calculation uses the
    // same units.
    private FilterResult CreateTile(SvgFilterTileElement element, FilterResult input, bool isLinear)
    {
        var subregion = FindSubregion(element, [input]);
        var tile = input is { IsSource: false, Subregion: { } inputSubregion }
            ? inputSubregion
            : _region;
        var filter = input.GetFilter(isLinear) is { } inputFilter
            ? new TileFilter(inputFilter, Scale(tile), Scale(subregion))
            : null;
        return new FilterResult(filter, isLinear, subregion, false, input.IsPrivate);
    }

    private FilterResult CreateTurbulence(SvgFilterTurbulenceElement element, bool isLinear)
    {
        // More octaves would not be visible.
        const int MaximumOctaveCount = 9;
        var subregion = FindSubregion(element, []);
        var frequency = CreateVector(element.BaseFrequencyX, element.BaseFrequencyY);
        if (frequency.X < 0 || frequency.Y < 0)
        {
            frequency = Vector2.Zero;
        }

        Vector2? tileSize = element.Stitching is SvgStitching.Stitch
            ? new Vector2(MathF.Truncate(subregion.Width), MathF.Truncate(subregion.Height))
            : null;
        var filter = new TurbulenceFilter(
            frequency / _target.FilterScale,
            int.Min(element.OctaveCount, MaximumOctaveCount),
            (float)element.Seed,
            element.Type is SvgTurbulenceKind.FractalNoise,
            tileSize,
            FindArea(subregion));
        return new FilterResult(filter, isLinear, subregion);
    }

    // Displays a file, or another element of the document.
    private FilterResult CreateImage(SvgFilterImageElement element)
    {
        const char LocalMark = '#';
        var subregion = FindSubregion(element, []);
        var area = FindArea(subregion);
        var isLocal = element.Href.StartsWith(LocalMark);
        var filter = isLocal
            ? CreateElementFilter(element, Scale(subregion), area)
            : CreateFileFilter(element, Scale(subregion), area);
        return new FilterResult(filter ?? FloodFilter.CreateTransparent(area), false, subregion, false, isLocal);
    }

    private DrawingFilter? CreateElementFilter(SvgFilterImageElement element, PaintRect destination, PaintRect area)
    {
        if (element.FindReferencedElement(element.Href[1..]) is not SvgElement target || !SvgScene.IsRendered(target))
        {
            return null;
        }

        var list = new DisplayListBuilder(_scene.Limits);
        list.Transform(Matrix3x2.CreateScale(_target.FilterScale) * Matrix3x2.CreateTranslation(destination.TopLeft));
        new SvgPainter(list, _scene).DrawChildren(_scene.GetSingleElement(target), SvgPaintContext.Default);
        return new DrawingFilter(list.Build(), area);
    }

    private PaintFilter? CreateFileFilter(SvgFilterImageElement element, PaintRect destination, PaintRect area)
    {
        // An SVG file first gets a size with its own ratio, so that it can fit like a picture with
        // pixels.
        if (_scene.Images.FindContent(element) is not { Image: ImageFile file }
            || file.GetImage(file.CreateContent(1).FindSize(destination.Size), _target.FilterScale, false) is not { } image)
        {
            return null;
        }

        var source = new PaintRect(0, 0, image.Width, image.Height);
        var place = destination;
        SvgViewBoxes.FitImage(element.AspectRatio, ref source, ref place);
        if (image is BitmapImage bitmap)
        {
            var visiblePlace = place.Intersect(area);
            var scale = source.Size / place.Size;
            var offset = source.TopLeft + ((visiblePlace.TopLeft - place.TopLeft) * scale);
            var size = visiblePlace.Size * scale;
            return visiblePlace.IsEmpty
                ? null
                : new BitmapFilter(bitmap, PaintRect.FromSize(offset.X, offset.Y, size.X, size.Y), visiblePlace);
        }

        var list = new DisplayListBuilder(_scene.Limits);
        list.Add(new ImageStep(image, source, place, false));
        return new DrawingFilter(list.Build(), area);
    }
}
