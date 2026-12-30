// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Filters;
using HyperText.Painting.Geometry;
using HyperText.Painting.Svg;

namespace HyperText.Painting.Effects;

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
        _backgrounds = new BackgroundPainter(list, scene, default);
    }

    // The caller saves the state before this, and draws the element after it. In the content of a clip path, only other clip
    // paths have an effect.
    public EffectScope Begin(EffectTarget target, bool hasOnlyShapes = false)
    {
        var effect = target.Style.Effect;
        var clipMasks = new List<SvgReference<SvgClipPathElement>>();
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
        var opacity = float.Clamp(effect.Opacity, 0, 1);
        var origin = target.FilterOrigin;
        var hasBackdrop = BeginBackdrop(target, opacity, blendMode);
        var hasLayer = !hasBackdrop && (opacity < 1 || blendMode is not PaintBlendMode.Normal || hasMask || clipMasks.Count > 0);
        if (hasLayer)
        {
            _list.BeginLayer(opacity, blendMode);
        }

        var filter = FilterFactory.Create(_scene, target);
        if (filter is not null)
        {
            _list.Save();
            _list.Transform(Matrix3x2.CreateTranslation(origin));
            _list.BeginFilter(filter);
            _list.Transform(Matrix3x2.CreateTranslation(-origin));
        }

        return new EffectScope(target, clipMasks, hasMask, hasLayer, filter is not null, hasBackdrop);
    }

    // Starts the layers for the property "backdrop-filter", if the element has it.
    public bool BeginBackdrop(EffectTarget target, float opacity = 1, PaintBlendMode blendMode = PaintBlendMode.Normal)
    {
        if (FilterFactory.CreateBackdrop(_scene, target) is not { } backdrop)
        {
            return false;
        }

        var origin = target.FilterOrigin;
        _list.Save();
        _list.Transform(Matrix3x2.CreateTranslation(origin));
        _list.BeginLayer(opacity, PaintBlendMode.Normal, backdrop);
        _list.Transform(Matrix3x2.CreateTranslation(-origin));
        if (blendMode is PaintBlendMode.Normal)
        {
            // This can become a layer for the boxes in this one, which must not see this backdrop.
            _list.Save();
        }
        else
        {
            // The colors of the box mix with the changed ones behind it.
            _list.BeginLayer(1, blendMode);
        }

        return true;
    }

    // Ends the inner layer. A mask can follow, which also hides the backdrop.
    public void EndBackdropContent()
    {
        _list.LimitBackdrops();
        _list.Restore();
    }

    public void EndBackdrop()
    {
        _list.Restore();
        _list.Restore();
    }

    public void End(EffectScope scope)
    {
        if (scope.HasFilter)
        {
            _list.Restore();
            _list.Restore();
        }

        if (scope.HasBackdrop)
        {
            EndBackdropContent();
        }

        if (scope.HasMask)
        {
            DrawMask(scope.Target);
        }

        foreach (var clipPath in scope.ClipMasks)
        {
            _list.BeginMask();
            _list.Transform(FindClipTransform(scope.Target, clipPath));
            foreach (var shape in FindClipShapes(clipPath))
            {
                _shapes.FindPainter(clipPath.Scene).Draw(shape, SvgPaintContext.ClipShapes);
            }

            _list.Restore();
        }

        if (scope.HasBackdrop)
        {
            EndBackdrop();
            return;
        }

        if (scope.HasLayer)
        {
            _list.Restore();
        }

        // Boxes in this one with a backdrop only see what is also in this one.
        var style = scope.Target.Style;
        var limitsBackdrops = WillChange.LimitsBackdrops(style)
            || style.Effect.ClipPath is not CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial };
        if (limitsBackdrops)
        {
            _list.LimitBackdrops();
        }

        // If the element has a layer of its own, that mixes with what is behind it, while everything in the element is isolated already.
        var isIsolated = limitsBackdrops || scope.Target is not SvgEffectTarget || style.Effect.Isolation is CssValueKeyword.Isolate;
        if (isIsolated && !scope.HasLayer)
        {
            _list.IsolateBlending();
        }
    }

    // Limits the drawing to the shapes of the property "clip-path". Those that are not possible as a path go to the list.
    private void AddClips(EffectTarget target, Element context, CssValue value, List<SvgReference<SvgClipPathElement>> masks)
    {
        switch (value)
        {
            case CssUrlValue url:
                if (_scene.References.FindResource<SvgClipPathElement>(context, url) is not { } clipPath)
                {
                    return;
                }

                AddClips(target, clipPath.Element, clipPath.Scene.Styles.GetStyle(clipPath.Element).Style.Effect.ClipPath, masks);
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
    private static ImmutableArray<PaintPath>? FindClipPaths(EffectTarget target, SvgReference<SvgClipPathElement> clipPath)
    {
        var transform = FindClipTransform(target, clipPath);
        var paths = ImmutableArray.CreateBuilder<PaintPath>();
        foreach (var node in FindClipShapes(clipPath))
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
    public static List<SvgNode> FindClipShapes(SvgReference<SvgClipPathElement> clipPath)
    {
        return clipPath.Scene.GetContent(clipPath.Element).Children.FindAll(static node =>
        {
            return node is SvgContainer { Element: SvgUseElement, Children: [var copy] }
                ? IsClipShape(copy)
                : IsClipShape(node);
        });
    }

    private static bool IsClipShape(SvgNode node)
    {
        return node is SvgShape { IsVisible: true, Path: not null } or SvgText { IsVisible: true };
    }

    // From the coordinates of the clip path to those of the target
    public static Matrix3x2 FindClipTransform(EffectTarget target, SvgReference<SvgClipPathElement> clipPath)
    {
        var scene = clipPath.Scene;
        var transform = scene.FindResourceTransform(clipPath.Element, scene.Styles.GetStyle(clipPath.Element).Style) * target.UserSpace;
        return clipPath.Element.ClipPathUnits is SvgUnits.ObjectBoundingBox
            ? FindBoundsTransform(target) * transform
            : transform;
    }

    private static Matrix3x2 FindBoundsTransform(EffectTarget target)
    {
        var box = target.ReferenceBox;
        return new Matrix3x2(box.Width, 0, 0, box.Height, box.Left, box.Top);
    }

    // A mask that does not exist hides a box of HTML, but it does not have an effect in SVG. In Chrome, a mask with an image for the border always hides a shape
    // completely, while we follow the CSS standard.
    private bool HasMask(EffectTarget target)
    {
        var images = target.Style.Effect.MaskImage;
        if (BorderImage.HasMask(target.Style) && (target is not SvgEffectTarget || BorderImage.FindMask(target.Style, _scene.Images) is not null))
        {
            return true;
        }

        if (BackgroundLayer.CountImages(images) == 0)
        {
            return false;
        }

        var image = images is CssListValue { Values: [var single] }
            ? single
            : images;
        if (target is not SvgEffectTarget || images is CssListValue { Values.Length: > 1 })
        {
            return true;
        }

        var url = image as CssUrlValue;
        return (url is not null && _scene.References.FindResource<SvgMaskElement>(target.Element, url) is not null)
            || (url is not { IsLocal: true } && _scene.Images.FindImage(image, target.Style) is { Image: not null });
    }

    private void DrawMask(EffectTarget target)
    {
        _list.BeginMask();
        var targets = target.MaskTargets;
        foreach (var part in targets)
        {
            // The images of a mask can also hide each other, but not those of another line.
            if (targets.Length > 1)
            {
                _list.BeginLayer(1);
            }

            DrawMaskImages(part);
            if (targets.Length > 1)
            {
                _list.Restore();
            }
        }

        _list.Restore();
    }

    private void DrawMaskImages(EffectTarget target)
    {
        var layers = BackgroundLayer.CreateMask(target.Style.Effect);
        for (var i = layers.Count - 1; i >= 0; i--)
        {
            DrawMaskLayer(target, layers[i]);
        }

        if (BorderImage.FindMask(target.Style, _scene.Images) is { } image)
        {
            var area = target.BorderArea;
            _list.Save();
            _list.Transform(target.MaskTransform);
            BorderImagePainter.Draw(_list, target.Style, image, area, area.Sides);
            _list.Restore();
        }
    }

    private void DrawMaskLayer(EffectTarget target, BackgroundLayer layer)
    {
        // The address of another file can stand for the whole image, or for an element "mask" in it.
        if (layer.Image is CssUrlValue url)
        {
            if (_scene.References.FindResource<SvgMaskElement>(target.Element, url) is { } mask)
            {
                DrawMaskElement(target, mask, layer);
                return;
            }

            if (url.IsLocal)
            {
                return;
            }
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

    private void DrawMaskElement(EffectTarget target, SvgReference<SvgMaskElement> reference, BackgroundLayer layer)
    {
        const float DefaultPosition = -10;
        const float DefaultSize = 120;
        var mask = reference.Element;
        var scene = reference.Scene;
        var area = scene.FindRectangle(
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
            || (hasMode && scene.Styles.GetStyle(mask).Style.Effect.MaskType is CssValueKeyword.Luminance);
        _list.Save();
        _list.Transform(target.UserSpace);
        _list.Clip(area, false);
        _list.BeginLayer(1, layer.BlendMode, isLuminance);
        if (mask.MaskContentUnits is SvgUnits.ObjectBoundingBox)
        {
            _list.Transform(FindBoundsTransform(target));
        }

        _shapes.FindPainter(scene).DrawChildren(scene.GetContent(mask), SvgPaintContext.Mask);
        _list.Restore();
        _list.Restore();
    }
}
