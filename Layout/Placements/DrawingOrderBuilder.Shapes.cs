// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Layout.Decorations;
using HyperText.Layout.Geometry;
using HyperText.Layout.Images;
using HyperText.Layout.Layers;
using HyperText.Layout.Outlines;
using HyperText.Layout.Positions;
using HyperText.Layout.Svg;
using TextNode = HyperText.Dom.Text;

namespace HyperText.Layout.Placements;

// The shapes, texts and images of SVG images. Their coordinates are those of the image.
internal sealed partial class DrawingOrderBuilder
{
    // The content of all patterns, masks and clip paths of the document
    public static Dictionary<Element, ImmutableArray<DrawingItem>> CreateContents(SvgScene scene, PlacementFactory factory, LayoutLimits limits)
    {
        var result = new Dictionary<Element, ImmutableArray<DrawingItem>>();
        foreach (var node in scene.Tree.Document.Descendants)
        {
            if (node is SvgElement element and (SvgPatternElement or SvgMaskElement or SvgClipPathElement) && !scene.HasCycle(element))
            {
                var list = new DrawingOrderList(new PlacementSpace(PlacementUnits.Drawing, null));
                var builder = new DrawingOrderBuilder(list, factory, scene, limits, default);
                builder.AddChildren(scene.GetContent(element));
                result.Add(element, list.Build());
            }
        }

        return result;
    }

    // The origin is the corner of the content of the box.
    private void AddShapes(SvgRootElement element, Vector2 origin)
    {
        var root = _scene.GetRoot(element);
        _list.Save();
        _list.Transform(new Matrix4x4(root.Transform * Matrix3x2.CreateTranslation(origin)), PlacementUnits.Drawing);
        AddChildren(root);
        _list.Restore();
    }

    private void AddChildren(SvgContainer container)
    {
        foreach (var child in container.Children)
        {
            AddNode(child);
        }
    }

    private void AddNode(SvgNode node)
    {
        var isEmpty = node is SvgShape { Path: null or { IsEmpty: true } } or SvgImage { FillBounds: null };
        if (isEmpty || _scene.Budget.DrawingCount <= 0 || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        _scene.Budget.DrawingCount--;
        _list.Save();
        _list.Transform(new Matrix4x4(node.Transform));
        _list.Save();
        BeginEffects(node);
        switch (node)
        {
            case SvgShape shape:
                AddShape(shape);
                break;
            case SvgText text:
                AddShapeText(text);
                break;
            case SvgImage image:
                AddShapeImage(image);
                break;
            case SvgForeignObject foreignObject:
                AddForeignObject(foreignObject);
                break;
            case SvgContainer container:
                if (container.Clip is { } clip)
                {
                    Clip(clip);
                }

                AddChildren(container);
                break;
            default:
                throw new ArgumentException($"The node {node.GetType().Name} is not defined.", nameof(node));
        }

        _list.Restore();
        if (node is not SvgForeignObject && OutlineCollector.IsVisible(node.Style) && node.StrokeBounds is { } bounds)
        {
            var zoom = node.Style.EffectiveZoom;
            var width = Math.Max(1, (int)(node.Style.Border.OutlineWidth / zoom));
            var distance = (int)MathF.Floor(node.Style.Border.OutlineOffset / zoom);
            AddOutline(FindOwner(node), [bounds.ToPhysicalRect()], width, distance);
        }

        _list.Restore();
    }

    private static PlacementOwner FindOwner(SvgNode node)
    {
        return new PlacementOwner(node.Element, null, node.Style);
    }

    // In contrast to a box, a shape only isolates its colors if it has effects.
    private void BeginEffects(SvgNode node)
    {
        var style = node.Style;

        // As in Chrome, "backdrop-filter" does not have an effect on shapes.
        var hasBackdrop = node is SvgForeignObject && StackingRules.HasBackdrop(style);
        var hasEffects = hasBackdrop || StackingRules.HasGroupEffect(style);
        if (!hasEffects && style.Effect.Isolation is not CssValueKeyword.Isolate)
        {
            return;
        }

        var clipPath = style.Effect.ClipPath is CssUrlValue
            ? null
            : new SvgClipPathFinder(node).Find(style.Effect.ClipPath);
        var clipShape = clipPath is null
            ? null
            : ShapePath.Create(clipPath, Units);
        var hasBlending = style.Effect.MixBlendMode is not CssValueKeyword.Normal;
        var isVisibleIfEmpty = StackingRules.IsVisibleIfEmpty(style);
        _list.BeginEffects(FindOwner(node), new GroupEffects(hasEffects, isVisibleIfEmpty, hasBlending, Units.ConvertRect(node.FillBounds ?? default), clipShape));
    }

    // The symbols at the corners can be between the inside and the line of the shape.
    private void AddShape(SvgShape shape)
    {
        if (shape.Path is not { } path || !shape.IsVisible)
        {
            return;
        }

        var style = shape.Style.Shape;
        var stroke = SvgPaints.HasStroke(shape.Style) && shape.Stroke.Width > 0
            ? shape.Stroke
            : null;
        var placement = new ShapePlacement(
            FindOwner(shape),
            Units.ConvertRect(shape.FillBounds ?? path.FindTightBounds()),
            Space.Matrix,
            ShapePath.Create(path.WithRule(style.FillRule is CssValueKeyword.Evenodd), Units),
            stroke);
        var parts = DrawnParts.None;
        foreach (var part in SvgPaints.FindOrder(shape.Style))
        {
            switch (part)
            {
                case CssValueKeyword.Fill:
                    parts |= SvgPaints.HasFill(shape.Style)
                        ? DrawnParts.Fill
                        : DrawnParts.None;
                    break;
                case CssValueKeyword.Stroke:
                    parts |= stroke is not null
                        ? DrawnParts.Stroke
                        : DrawnParts.None;
                    break;
                case CssValueKeyword.Markers:
                    var places = SvgMarkerPlacer.Find(_scene, shape);
                    if (places.Count > 0)
                    {
                        AddShapeParts(placement, parts);
                        parts = DrawnParts.None;
                        AddMarkers(places);
                    }

                    break;
                default:
                    throw new InvalidOperationException($"The part '{part}' of a shape is not defined.");
            }
        }

        AddShapeParts(placement, parts);
    }

    private void AddShapeParts(ShapePlacement shape, DrawnParts parts)
    {
        if (parts is not DrawnParts.None)
        {
            _list.Add(DrawingItemKind.Shape, shape, parts);
        }
    }

    private void AddMarkers(List<SvgMarkerPlace> places)
    {
        foreach (var place in places)
        {
            _list.Save();
            _list.Transform(new Matrix4x4(place.Transform));
            if (place.Clip is { } clip)
            {
                Clip(clip);
            }

            FindBuilder(place.Scene).AddNode(place.Content);
            _list.Restore();
        }
    }

    // Adds the elements of another file to the same list.
    private DrawingOrderBuilder FindBuilder(SvgScene scene)
    {
        return scene == _scene
            ? this
            : new DrawingOrderBuilder(_list, _factory, scene, _limits, default);
    }

    // The letters are in the order from the left to the right, so an element with effects can have
    // several groups.
    private void AddShapeText(SvgText text)
    {
        DecorationSeries? series = null;
        var openSpans = new List<SvgTextSpan>();
        foreach (var fragment in text.Fragments)
        {
            ChangeSpans(openSpans, fragment.Span);
            if (fragment.IsHidden || !fragment.Span.IsVisible)
            {
                continue;
            }

            if (DecorationSeries.IsNecessary(fragment.Span.ScaledStyle.Text.Decorations))
            {
                series ??= DecorationSeries.Create(text);
            }

            AddFragment(text, fragment, series);
        }

        while (openSpans.Count > 0)
        {
            openSpans.RemoveAt(openSpans.Count - 1);
            _list.Restore();
        }
    }

    // Ends the effects of the elements that do not contain the next letters, and starts those that
    // do.
    private void ChangeSpans(List<SvgTextSpan> openSpans, SvgTextSpan span)
    {
        var spans = new List<SvgTextSpan>();
        for (var current = span; current.ParentSpan is not null; current = current.ParentSpan)
        {
            spans.Insert(0, current);
        }

        var count = 0;
        while (count < spans.Count && count < openSpans.Count && spans[count] == openSpans[count])
        {
            count++;
        }

        while (openSpans.Count > count)
        {
            openSpans.RemoveAt(openSpans.Count - 1);
            _list.Restore();
        }

        for (var i = count; i < spans.Count; i++)
        {
            openSpans.Add(spans[i]);
            _list.Save();
            BeginEffects(spans[i]);
        }
    }

    private void AddFragment(SvgText text, SvgTextFragment fragment, DecorationSeries? series)
    {
        // The letters have the size of the font on the screen, and the result has that of the
        // style.
        var transform = fragment.FindLineTransform(out var origin);
        if (!Matrix3x2.Invert(transform, out _))
        {
            return;
        }

        var span = fragment.Span;
        var lineUnits = new PlacementUnits(1 / span.Scale, Vector2.Zero);
        var baseline = origin + new Vector2(0, span.Metrics.Ascent.ToSingle());
        var content = text.Block.InlineContent;
        var source = new TextSource(
            fragment.Shape,
            baseline,
            lineUnits,
            lineUnits.ConvertMatrix(transform, Units),
            content.Text,
            new TextRange(fragment.Shape.Start, fragment.Shape.End));
        if (content.Map.FindPosition(fragment.Shape.Start, false) is { Node: TextNode node })
        {
            source.FindNode(node, content.Map);
        }

        var placement = new TextPlacement(FindOwner(span), Units.ConvertRect(fragment.FindBounds()), Space.Matrix, source) { IsSvgText = true };
        if (!span.ScaledStyle.Text.Decorations.IsEmpty)
        {
            var decorations = new SvgTextDecorations(fragment, origin, series, Fonts);
            placement.Decorations = new DecorationFactory(decorations.Placer, Fonts, lineUnits, span.FindDecorationNode().Element)
                .Create(decorations.Decorations, decorations.Boxes, fragment.Shape, baseline, decorations.Ascent);
        }

        _list.Add(DrawingItemKind.Text, placement);
    }

    private void AddShapeImage(SvgImage image)
    {
        if (!image.IsVisible || image.Image is not SizedImage file || image.Place.IsEmpty)
        {
            return;
        }

        var place = image.Place;
        var content = place;
        if (file.HasPixels)
        {
            // A part of the image can be outside of the area. The result contains the place of the
            // whole image.
            var size = file.CreateContent(1).FindSize(place.Size);
            var source = PaintRect.FromSize(0, 0, size.X, size.Y);
            var destination = place;
            SvgViewBoxes.FitImage(image.AspectRatio, ref source, ref destination);
            var scale = destination.Size / source.Size;
            var corner = destination.TopLeft - (source.TopLeft * scale);
            content = PaintRect.FromSize(corner.X, corner.Y, size.X * scale.X, size.Y * scale.Y);
        }

        var box = new BoxPlacement(FindOwner(image), Units.ConvertRect(place), Space.Matrix)
        {
            ContentBounds = Units.ConvertRect(content),
            ImageUri = file.Uri,
        };
        _list.Save();
        if (place.Unite(content) != place)
        {
            Clip(place);
        }

        _list.Add(DrawingItemKind.Image, box);
        _list.Restore();
    }

    // The boxes of HTML have pixels of the screen, like those of the page.
    private void AddForeignObject(SvgForeignObject element)
    {
        var units = new PlacementUnits(1 / element.Style.EffectiveZoom, Vector2.Zero);
        _list.Save();
        _list.Transform(new Matrix4x4(element.BoxTransform), units);
        var builder = new DrawingOrderBuilder(_list, _factory, _scene, _limits, default);
        builder.VisitBoxLayer(new PaintLayer(element.Box, element.Offset, null, null));
        _list.Restore();
    }
}
