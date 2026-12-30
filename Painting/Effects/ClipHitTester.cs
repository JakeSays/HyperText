// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Painting.Skia;
using HyperText.Painting.Svg;

namespace HyperText.Painting.Effects;

// Tells whether the property "clip-path" hides a point, so that the mouse does not hit anything there.
internal sealed class ClipHitTester
{
    private readonly SvgScene _scene;

    public ClipHitTester(SvgScene scene)
    {
        _scene = scene;
    }

    // The point is in the coordinates of the target.
    public bool IsInside(EffectTarget target, Vector2 point)
    {
        return IsInside(target, target.Element, target.Style.Effect.ClipPath, point);
    }

    private bool IsInside(EffectTarget target, Element context, CssValue value, Vector2 point)
    {
        if (value is CssUrlValue url)
        {
            return _scene.References.FindResource<SvgClipPathElement>(context, url) is not { } clipPath || IsInside(target, clipPath, point);
        }

        return EffectPainter.FindClipShape(target, value) is not { } path || SkiaPaths.Contains(path, point);
    }

    private bool IsInside(EffectTarget target, SvgReference<SvgClipPathElement> clipPath, Vector2 point)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack()
            || !IsInside(target, clipPath.Element, clipPath.Scene.Styles.GetStyle(clipPath.Element).Style.Effect.ClipPath, point)
            || !Matrix3x2.Invert(EffectPainter.FindClipTransform(target, clipPath), out var inverse))
        {
            return false;
        }

        var clipPoint = Vector2.Transform(point, inverse);
        return EffectPainter.FindClipShapes(clipPath).Exists(node => IsInShape(node, clipPoint));
    }

    private bool IsInShape(SvgNode node, Vector2 parentPoint)
    {
        if (!Matrix3x2.Invert(node.Transform, out var inverse))
        {
            return false;
        }

        var point = Vector2.Transform(parentPoint, inverse);
        if (!IsInside(new SvgEffectTarget(node), point))
        {
            return false;
        }

        switch (node)
        {
            case SvgContainer { Children: [var copy] }:
                return IsInShape(copy, point);
            case SvgShape { Path: { } path }:
                var isEvenOdd = node.Style.Shape.ClipRule is CssValueKeyword.Evenodd;
                return SkiaPaths.Contains(path.WithRule(isEvenOdd), point);
            case SvgText text:
                return text.Fragments.Exists(fragment => IsInText(fragment, point));
            default:
                return false;
        }
    }

    // The exact shape of the letters does not matter for the mouse.
    private static bool IsInText(SvgTextFragment fragment, Vector2 point)
    {
        var bounds = fragment.FindBounds();
        return !fragment.IsHidden && point.X >= bounds.Left && point.X <= bounds.Right && point.Y >= bounds.Top && point.Y <= bounds.Bottom;
    }
}
