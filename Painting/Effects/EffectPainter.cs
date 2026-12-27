// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Dom.Svg;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Display;
using Std.Html.Painting.Filters;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Svg;

namespace Std.Html.Painting.Effects;

// Changes the look of a finished element: its opacity, the visible part, and the way it mixes with everything behind it.
internal sealed class EffectPainter
{
    // The area inside of more paths would need too much time to calculate, so a mask replaces them.
    private const int MaximumPathCount = 42;

    private readonly DisplayListBuilder _list;
    private readonly SvgScene _scene;
    private readonly SvgPainter _shapes;
    private readonly BackgroundPainter _backgrounds;

    public EffectPainter(DisplayListBuilder list, SvgScene scene, SvgPainter shapes)
    {
        _list = list;
        _scene = scene;
        _shapes = shapes;
        _backgrounds = new BackgroundPainter(list, scene.Images, default);
    }

    // The caller saves the state before this, and draws the element after it. In the content of a clip path, only other clip
    // paths have an effect.
    public EffectScope Begin(EffectTarget target, bool hasOnlyShapes = false)
    {
        var effect = target.Style.Effect;
        var clipMasks = new List<SvgClipPathElement>();
        AddClips(target, target.Element, effect.ClipPath, clipMasks);
        if (hasOnlyShapes)
        {
            if (clipMasks.Count > 0)
            {
                _list.BeginLayer(1);
            }

            return new EffectScope(target, clipMasks, false, clipMasks.Count > 0);
        }

        var blendMode = BlendModes.Create(effect.MixBlendMode);
        var hasMask = HasMask(target);
        var hasLayer = effect.Opacity < 1 || blendMode is not PaintBlendMode.Normal || hasMask || clipMasks.Count > 0;
        if (hasLayer)
        {
            _list.BeginLayer(float.Clamp(effect.Opacity, 0, 1), blendMode);
        }

        var filter = FilterFactory.Create(_scene, target);
        if (filter is not null)
        {
            var origin = target.FilterOrigin;
            _list.Save();
            _list.Transform(Matrix3x2.CreateTranslation(origin));
            _list.BeginFilter(filter);
            _list.Transform(Matrix3x2.CreateTranslation(-origin));
        }

        return new EffectScope(target, clipMasks, hasMask, hasLayer, filter is not null);
    }

    public void End(EffectScope scope)
    {
        if (scope.HasFilter)
        {
            _list.Restore();
            _list.Restore();
        }

        if (scope.HasMask)
        {
            DrawMask(scope.Target);
        }

        foreach (var clipPath in scope.ClipMasks)
        {
            _list.BeginMask();
            _list.Transform(FindClipTransform(_scene, scope.Target, clipPath));
            foreach (var shape in FindClipShapes(_scene, clipPath))
            {
                _shapes.Draw(shape, SvgPaintContext.ClipShapes);
            }

            _list.Restore();
        }

        if (scope.HasLayer)
        {
            _list.Restore();
        }
    }

    // Limits the drawing to the shapes of the property "clip-path". Those that are not possible as a path go to the list.
    private void AddClips(EffectTarget target, Element context, CssValue value, List<SvgClipPathElement> masks)
    {
        switch (value)
        {
            case CssUrlValue url:
                if (_scene.FindResource<SvgClipPathElement>(context, url) is not { } clipPath)
                {
                    return;
                }

                AddClips(target, clipPath, _scene.Styles.GetStyle(clipPath).Style.Effect.ClipPath, masks);
                if (FindClipPaths(target, clipPath) is { } paths)
                {
                    _list.ClipPaths(paths);
                }
                else
                {
                    masks.Add(clipPath);
                }

                break;
            default:
                if (FindClipShape(target, value) is { } shape)
                {
                    _list.ClipPaths([shape]);
                }

                break;
        }
    }

    // The path of a function such as "circle()" or of a box. The result is null if the property does not hide anything.
    public static PaintPath? FindClipShape(EffectTarget target, CssValue value)
    {
        return value switch
        {
            CssListValue { Values: [var shape, CssKeywordValue box] } => target.FindShapePath(shape, box.Keyword),
            CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial } => null,
            CssKeywordValue box => target.FindBoxPath(box.Keyword),
            CssListValue { Values: [CssKeywordValue box] } => target.FindBoxPath(box.Keyword),
            CssListValue { Values: [var shape] } => target.FindShapePath(shape, CssValueKeyword.BorderBox),
            _ => target.FindShapePath(value, CssValueKeyword.BorderBox),
        };
    }

    // The visible area is that inside of any of the paths. The result is null if this needs a mask.
    private ImmutableArray<PaintPath>? FindClipPaths(EffectTarget target, SvgClipPathElement clipPath)
    {
        var transform = FindClipTransform(_scene, target, clipPath);
        var paths = ImmutableArray.CreateBuilder<PaintPath>();
        foreach (var node in FindClipShapes(_scene, clipPath))
        {
            var pathTransform = node.Transform * transform;
            var shape = node;
            if (node is SvgContainer { Children: [var child] })
            {
                pathTransform = child.Transform * pathTransform;
                shape = child;
            }

            if (HasClipPath(node) || HasClipPath(shape) || shape is not SvgShape { Path: { } path } || paths.Count == MaximumPathCount)
            {
                return null;
            }

            var isEvenOdd = shape.Style.Shape.ClipRule is CssValueKeyword.Evenodd;
            paths.Add(path.WithRule(isEvenOdd).Transform(pathTransform));
        }

        return paths.DrainToImmutable();
    }

    private static bool HasClipPath(SvgNode node)
    {
        return node.Style.Effect.ClipPath is not CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial };
    }

    // Only shapes, texts, and single copies of them are possible in a clip path.
    public static List<SvgNode> FindClipShapes(SvgScene scene, SvgClipPathElement clipPath)
    {
        return scene.GetContent(clipPath).Children.FindAll(static node => node is SvgContainer { Element: SvgUseElement, Children: [var copy] }
            ? IsClipShape(copy)
            : IsClipShape(node));
    }

    private static bool IsClipShape(SvgNode node)
    {
        return node is SvgShape { IsVisible: true, Path: not null } or SvgText { IsVisible: true };
    }

    // From the coordinates of the clip path to those of the target
    public static Matrix3x2 FindClipTransform(SvgScene scene, EffectTarget target, SvgClipPathElement clipPath)
    {
        var transform = scene.FindResourceTransform(clipPath, scene.Styles.GetStyle(clipPath).Style) * target.UserSpace;
        return clipPath.ClipPathUnits is SvgUnits.ObjectBoundingBox
            ? FindBoundsTransform(target) * transform
            : transform;
    }

    private static Matrix3x2 FindBoundsTransform(EffectTarget target)
    {
        var box = target.ReferenceBox;
        return new Matrix3x2(box.Width, 0, 0, box.Height, box.Left, box.Top);
    }

    // A mask that does not exist hides a box of HTML, but it has no effect in SVG.
    private bool HasMask(EffectTarget target)
    {
        var images = target.Style.Effect.MaskImage;
        if (BackgroundLayer.CountImages(images) == 0)
        {
            return false;
        }

        var image = images is CssListValue { Values: [var single] }
            ? single
            : images;
        return target is not SvgEffectTarget
            || image is not CssUrlValue url
            || (url.IsLocal
                ? _scene.FindResource<SvgMaskElement>(target.Element, url) is not null
                : _scene.Images.FindImage(url.Address) is not null);
    }

    private void DrawMask(EffectTarget target)
    {
        _list.BeginMask();
        var layers = BackgroundLayer.CreateMask(target.Style.Effect);
        for (var i = layers.Count - 1; i >= 0; i--)
        {
            DrawMaskLayer(target, layers[i]);
        }

        _list.Restore();
    }

    private void DrawMaskLayer(EffectTarget target, BackgroundLayer layer)
    {
        if (layer.Image is CssUrlValue { IsLocal: true } url)
        {
            if (_scene.FindResource<SvgMaskElement>(target.Element, url) is { } mask)
            {
                DrawMaskElement(target, mask, layer);
            }

            return;
        }

        var isLuminance = layer.MaskMode is CssValueKeyword.Luminance;
        if (isLuminance)
        {
            _list.BeginLayer(1, layer.BlendMode, true);
        }

        _list.Save();
        _list.Transform(target.MaskTransform);
        _backgrounds.DrawMask(target.Style, target.FindMaskArea(layer), layer);
        _list.Restore();
        if (isLuminance)
        {
            _list.Restore();
        }
    }

    private void DrawMaskElement(EffectTarget target, SvgMaskElement mask, BackgroundLayer layer)
    {
        const float DefaultPosition = -10;
        const float DefaultSize = 120;
        var area = _scene.FindRectangle(
            mask,
            mask.MaskUnits,
            target.ReferenceBox,
            mask.GetAttributeWithNamespace(null, "x"),
            mask.GetAttributeWithNamespace(null, "y"),
            mask.GetAttributeWithNamespace(null, "width"),
            mask.GetAttributeWithNamespace(null, "height"),
            DefaultPosition,
            DefaultSize);
        var hasMode = layer.MaskMode is CssValueKeyword.MatchSource;
        var isLuminance = layer.MaskMode is CssValueKeyword.Luminance
            || (hasMode && _scene.Styles.GetStyle(mask).Style.Effect.MaskType is CssValueKeyword.Luminance);
        _list.Save();
        _list.Transform(target.UserSpace);
        _list.Clip(area, false);
        _list.BeginLayer(1, layer.BlendMode, isLuminance);
        if (mask.MaskContentUnits is SvgUnits.ObjectBoundingBox)
        {
            _list.Transform(FindBoundsTransform(target));
        }

        _shapes.DrawChildren(_scene.GetContent(mask), SvgPaintContext.Mask);
        _list.Restore();
        _list.Restore();
    }
}
