// Copyright (C) 2007 Rob Buis <buis@kde.org>
// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Layout.Svg;
using HyperText.Painting.Effects;
using HyperText.Painting.Pages;
using HyperText.Painting.Skia;

namespace HyperText.Painting.Svg;

// Finds the shape at a point of an SVG image. What is drawn last is on top.
internal sealed class SvgHitTester
{
    private readonly SvgScene _scene;

    public SvgHitTester(SvgScene scene)
    {
        _scene = scene;
    }

    // The point is relative to the content of the box, in pixels of the screen. The hit is that of
    // the box, and the result contains the shape instead. The result is null if the point is beside
    // all shapes.
    public PageHit? Find(SvgRootElement element, HitPoint point, PageHit boxHit)
    {
        var root = _scene.GetRoot(element);
        return Matrix3x2.Invert(root.Transform, out var inverse)
            ? FindInChildren(root, point.Transform(inverse), boxHit)
            : null;
    }

    private PageHit? FindInChildren(SvgContainer container, HitPoint point, PageHit boxHit)
    {
        for (var i = container.Children.Count - 1; i >= 0; i--)
        {
            if (Find(container.Children[i], point, boxHit) is { } hit)
            {
                return hit;
            }
        }

        return null;
    }

    private PageHit? Find(SvgNode node, HitPoint parentPoint, PageHit boxHit)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack() || !Matrix3x2.Invert(node.Transform, out var inverse))
        {
            return null;
        }

        var point = parentPoint.Transform(inverse);
        if (!IsInsideClipPath(node, point))
        {
            return null;
        }

        switch (node)
        {
            case SvgContainer container:
                if (container.Clip is { } clip && !Contains(clip, point))
                {
                    return null;
                }

                var hit = FindInChildren(container, point, boxHit) ?? FindBounds(node, point, boxHit);
                return hit is { } copyHit && container.Element is SvgUseElement copy
                    ? FindCopiedElement(copy, copyHit)
                    : hit;
            case SvgShape shape:
                return IsHit(shape, point)
                    ? boxHit.WithElement(node.Element, node.Style)
                    : null;
            case SvgText text:
                return FindInText(text, point, boxHit) ?? FindBounds(node, point, boxHit);
            case SvgImage:
                var isImageHit = CanHit(node, true) && node.FillBounds is { } bounds && Contains(bounds, point);
                return isImageHit
                    ? boxHit.WithElement(node.Element, node.Style)
                    : null;
            case SvgForeignObject foreignObject:
                return Matrix3x2.Invert(foreignObject.BoxTransform, out var boxInverse)
                    ? PageHitTester.FindInForeignObject(foreignObject, point.Transform(boxInverse), _scene)
                    : null;
            default:
                throw new ArgumentException($"The node {node.GetType().Name} is not defined.", nameof(node));
        }
    }

    // A page only sees the element "use" and not the copy, except for a link that is a part of the
    // copy.
    private static PageHit FindCopiedElement(SvgUseElement copy, PageHit hit)
    {
        var node = hit.Element;
        while (node is SvgElement element && element is not SvgRootElement)
        {
            if (element is SvgAnchorElement { Href: not "" } && !element.Contains(copy))
            {
                return hit;
            }

            node = element.Parent as Element;
        }

        return hit.WithElement(copy, hit.Style);
    }

    // With this value of the property, the whole rectangle around a group counts.
    private static PageHit? FindBounds(SvgNode node, HitPoint point, PageHit boxHit)
    {
        return node.Style.User.PointerEvents is CssValueKeyword.BoundingBox && node.FillBounds is { } bounds && Contains(bounds, point)
            ? boxHit.WithElement(node.Element, node.Style)
            : null;
    }

    // The letters count as rectangles, so that a link does not have any holes.
    private PageHit? FindInText(SvgText text, HitPoint point, PageHit boxHit)
    {
        for (var i = text.Fragments.Count - 1; i >= 0; i--)
        {
            var fragment = text.Fragments[i];
            var span = fragment.Span;
            var isHit = !fragment.IsHidden
                && CanHit(span, SvgPaints.HasFill(span.Style) || SvgPaints.HasStroke(span.Style))
                && IsInFragment(fragment, point)
                && IsInsideClipPaths(span, point);
            if (isHit)
            {
                return boxHit.WithElement(span.Element, span.Style).WithText();
            }
        }

        return FindSpanBounds(text.Root, point, boxHit);
    }

    // The same as for groups, for the parts of a text.
    private static PageHit? FindSpanBounds(SvgTextSpan span, HitPoint point, PageHit boxHit)
    {
        for (var i = span.Content.Count - 1; i >= 0; i--)
        {
            if (span.Content[i] is SvgTextSpan child && FindSpanBounds(child, point, boxHit) is { } hit)
            {
                return hit;
            }
        }

        var isHit = span.ParentSpan is not null
            && span.Style.User.PointerEvents is CssValueKeyword.BoundingBox
            && point.Touches(span.FindOwnBounds());
        return isHit
            ? boxHit.WithElement(span.Element, span.Style)
            : null;
    }

    // As in Chromium, only rotated letters have an exact edge. The others have at least the size of
    // the mouse pointer.
    private static bool IsInFragment(SvgTextFragment fragment, HitPoint point)
    {
        var scale = Matrix3x2.CreateScale(1 / fragment.Span.Scale);
        if (fragment.Angle == 0)
        {
            return point.Touches(fragment.Rect.Transform(scale).RoundToLayoutUnits());
        }

        return Matrix3x2.Invert(fragment.FindRotation() * scale, out var inverse)
            && ContainsWithEdges(fragment.Rect, Vector2.Transform(point.Point, inverse));
    }

    private bool IsInsideClipPaths(SvgTextSpan span, HitPoint point)
    {
        for (var current = span; current.ParentSpan is not null; current = current.ParentSpan)
        {
            if (!IsInsideClipPath(current, point))
            {
                return false;
            }
        }

        return true;
    }

    // Whether the property "pointer-events" lets the mouse hit a text or an image.
    private static bool CanHit(SvgNode node, bool hasPaint)
    {
        switch (node.Style.User.PointerEvents)
        {
            case CssValueKeyword.Auto:
            case CssValueKeyword.Visiblepainted:
                return node.IsVisible && hasPaint;
            case CssValueKeyword.Visible:
            case CssValueKeyword.Visiblefill:
            case CssValueKeyword.Visiblestroke:
                return node.IsVisible;
            case CssValueKeyword.Painted:
                return hasPaint;
            case CssValueKeyword.Fill:
            case CssValueKeyword.Stroke:
            case CssValueKeyword.All:
            case CssValueKeyword.BoundingBox:
                return true;
            case CssValueKeyword.None:
                return false;
            default:
                throw new ArgumentException("The value of the property \"pointer-events\" is not defined.", nameof(node));
        }
    }

    private static bool IsHit(SvgShape shape, HitPoint point)
    {
        var style = shape.Style;
        switch (style.User.PointerEvents)
        {
            case CssValueKeyword.Auto:
            case CssValueKeyword.Visiblepainted:
                return shape.IsVisible
                    && ((SvgPaints.HasStroke(style) && IsOnStroke(shape, point)) || (SvgPaints.HasFill(style) && IsInside(shape, point)));
            case CssValueKeyword.Visible:
                return shape.IsVisible && (IsOnStroke(shape, point) || IsInside(shape, point));
            case CssValueKeyword.Visiblefill:
                return shape.IsVisible && IsInside(shape, point);
            case CssValueKeyword.Visiblestroke:
                return shape.IsVisible && IsOnStroke(shape, point);
            case CssValueKeyword.Painted:
                return (SvgPaints.HasStroke(style) && IsOnStroke(shape, point)) || (SvgPaints.HasFill(style) && IsInside(shape, point));
            case CssValueKeyword.All:
                return IsOnStroke(shape, point) || IsInside(shape, point);
            case CssValueKeyword.Fill:
                return IsInside(shape, point);
            case CssValueKeyword.Stroke:
                return IsOnStroke(shape, point);
            case CssValueKeyword.BoundingBox:
                return shape.FillBounds is { } bounds && Contains(bounds, point);
            case CssValueKeyword.None:
                return false;
            default:
                throw new ArgumentException("The value of the property \"pointer-events\" is not defined.", nameof(shape));
        }
    }

    private static bool IsInside(SvgShape shape, HitPoint point)
    {
        var isEvenOdd = shape.Style.Shape.FillRule is CssValueKeyword.Evenodd;
        return shape.Path is { } path && SkiaPaths.Contains(path.WithRule(isEvenOdd), point.Point);
    }

    private static bool IsOnStroke(SvgShape shape, HitPoint point)
    {
        if (shape.Path is not { } path || shape.Stroke.Width <= 0)
        {
            return false;
        }

        if (!shape.HasFixedStroke)
        {
            return SkiaPaths.StrokeContains(path, shape.Stroke, point.Point);
        }

        var transform = shape.FindFixedStrokeTransform();
        return SkiaPaths.StrokeContains(path.Transform(transform), shape.Stroke, Vector2.Transform(point.Point, transform));
    }

    private bool IsInsideClipPath(SvgNode node, HitPoint point)
    {
        return node.Style.Effect.ClipPath is CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial }
            || new ClipHitTester(_scene).IsInside(new SvgEffectTarget(node), point.Point);
    }

    private static bool Contains(PaintRect rect, HitPoint point)
    {
        return ContainsWithEdges(rect, point.Point);
    }

    private static bool ContainsWithEdges(PaintRect rect, Vector2 point)
    {
        return point.X >= rect.Left && point.X <= rect.Right && point.Y >= rect.Top && point.Y <= rect.Bottom;
    }
}
