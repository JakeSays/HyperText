// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Layout.Outlines;
using HyperText.Layout.Svg;
using HyperText.Painting.Display;
using HyperText.Painting.Effects;
using HyperText.Painting.Layers;
using HyperText.Painting.Outlines;
using HyperText.Painting.Pages;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// Draws the shapes of SVG images.
internal sealed class SvgPainter
{
    private readonly DisplayListBuilder _list;
    private readonly SvgPaintScene _scene;
    private readonly SvgFillFactory _fills;
    private readonly SvgTextPainter _texts;

    public EffectPainter Effects { get; }

    public SvgPainter(DisplayListBuilder list, SvgPaintScene scene)
    {
        _list = list;
        _scene = scene;
        _fills = new SvgFillFactory(scene);
        Effects = new EffectPainter(list, scene, this);
        _texts = new SvgTextPainter(list, scene, _fills, Effects);
    }

    // Draws the image of an "svg" element. The origin is the corner of its content on the screen.
    public void DrawRoot(SvgRootElement element, Vector2 origin)
    {
        var root = _scene.GetRoot(element);
        _list.Save();
        _list.Transform(root.Transform * Matrix3x2.CreateTranslation(origin));
        DrawChildren(root, SvgPaintContext.Default);
        _list.Restore();
    }

    // Draws some letters again with the colors for selected text. The current coordinates are those
    // of the line with the letters.
    public void DrawSelectedText(SvgTextFragment fragment, SelectionStyle style)
    {
        _texts.DrawSelected(fragment, style);
    }

    public void DrawChildren(SvgContainer container, SvgPaintContext context)
    {
        foreach (var child in container.Children)
        {
            Draw(child, context);
        }
    }

    public void Draw(SvgNode node, SvgPaintContext context)
    {
        // An empty shape does not even have a filter.
        var isEmpty = node is SvgShape { Path: null or { IsEmpty: true } } or SvgImage { FillBounds: null };
        if (isEmpty || _scene.Budget.DrawingCount <= 0 || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        _scene.Budget.DrawingCount--;
        _list.Save();
        _list.Transform(node.Transform);
        var innerContext = context.Enter(node.Transform);
        var effects = Effects.Begin(new SvgEffectTarget(node), context.HasOnlyShapes);
        switch (node)
        {
            case SvgShape shape:
                DrawShape(shape, innerContext);
                break;
            case SvgText text:
                _texts.Draw(text, innerContext);
                break;
            case SvgImage image:
                if (image.IsVisible && !innerContext.HasOnlyShapes && SvgImagePainter.CreateStep(image) is { } step)
                {
                    _list.Add(step);
                }

                break;
            case SvgForeignObject foreignObject:
                if (!innerContext.HasOnlyShapes)
                {
                    DocumentPainter.PaintForeignObject(_list, _scene, foreignObject);
                }

                break;
            case SvgContainer container:
                DrawContainer(container, innerContext);
                break;
            default:
                throw new ArgumentException($"The node {node.GetType().Name} is not defined.", nameof(node));
        }

        Effects.End(effects);
        if (!context.HasOnlyShapes && node is not SvgForeignObject && OutlineCollector.IsVisible(node.Style))
        {
            DrawOutline(node);
        }

        if (!context.HasOnlyShapes && _scene.Paper.IsPaper)
        {
            PageLinks.AddShape(_list, node);
        }

        _list.Restore();
    }

    // The outline has the coordinates of the image, for example around a link with the focus.
    private void DrawOutline(SvgNode node)
    {
        if (node.StrokeBounds is { } bounds)
        {
            var zoom = node.Style.EffectiveZoom;
            var width = Math.Max(1, (int)(node.Style.Border.OutlineWidth / zoom));
            var distance = (int)MathF.Floor(node.Style.Border.OutlineOffset / zoom);
            OutlinePainter.Draw(_list, node.Style, [bounds.ToPhysicalRect()], width, distance);
        }
    }

    private void DrawContainer(SvgContainer container, SvgPaintContext context)
    {
        if (container.Clip is { } clip)
        {
            _list.Save();
            _list.Clip(clip);
        }

        if (container.Element is SvgUseElement)
        {
            context = context.WithPaints(CreatePaints(container, context, Matrix3x2.Identity));
        }

        DrawChildren(container, context);
        if (container.Clip is not null)
        {
            _list.Restore();
        }
    }

    // The colors that "context-fill" and "context-stroke" stand for in a copy or a symbol
    private static SvgContextPaints CreatePaints(SvgNode node, SvgPaintContext context, Matrix3x2 transform)
    {
        var shape = node.Style.Shape;
        var none = new SvgContextPaint(node, CssKeywordValue.Create(CssValueKeyword.None));
        return new SvgContextPaints(
            SvgContextPaints.Resolve(node, shape.Fill, context.Paints) ?? none,
            SvgContextPaints.Resolve(node, shape.Stroke, context.Paints) ?? none,
            transform);
    }

    private void DrawShape(SvgShape shape, SvgPaintContext context)
    {
        if (shape.Path is not { } path || !shape.IsVisible)
        {
            return;
        }

        var style = shape.Style.Shape;
        var hasSoftEdges = style.ShapeRendering is not CssValueKeyword.Crispedges and not CssValueKeyword.Optimizespeed;
        if (context.HasOnlyShapes)
        {
            var isClipEvenOdd = style.ClipRule is CssValueKeyword.Evenodd;
            _list.DrawPath(path.WithRule(isClipEvenOdd), PaintColor.Black, null, hasSoftEdges);
            return;
        }

        foreach (var part in SvgPaints.FindOrder(shape.Style))
        {
            switch (part)
            {
                case CssValueKeyword.Fill:
                    var isEvenOdd = style.FillRule is CssValueKeyword.Evenodd;
                    if (_fills.Create(shape, style.Fill, style.FillOpacity, context) is { } fill)
                    {
                        _list.Add(new PathStep(path.WithRule(isEvenOdd), fill.Fill, fill.Opacity, null, hasSoftEdges));
                    }

                    break;
                case CssValueKeyword.Stroke:
                    DrawStroke(shape, path, context, hasSoftEdges);
                    break;
                case CssValueKeyword.Markers:
                    DrawMarkers(shape, context);
                    break;
                default:
                    throw new InvalidOperationException($"The part '{part}' of a shape is not defined.");
            }
        }
    }

    private void DrawStroke(SvgShape shape, PaintPath path, SvgPaintContext context, bool hasSoftEdges)
    {
        if (shape.Stroke.Width <= 0 || !SvgPaints.HasStroke(shape.Style))
        {
            return;
        }

        var style = shape.Style.Shape;
        if (!shape.HasFixedStroke)
        {
            if (_fills.Create(shape, style.Stroke, style.StrokeOpacity, context) is { } fill)
            {
                _list.Add(new PathStep(path, fill.Fill, fill.Opacity, shape.Stroke, hasSoftEdges));
            }

            return;
        }

        // The path has the coordinates of the screen, so that its transformation does not change
        // the line.
        var transform = shape.FindFixedStrokeTransform();
        if (Matrix3x2.Invert(transform, out var inverse) && _fills.Create(shape, style.Stroke, style.StrokeOpacity, context, transform) is { } fixedFill)
        {
            _list.Save();
            _list.Transform(inverse);
            _list.Add(new PathStep(path.Transform(transform), fixedFill.Fill, fixedFill.Opacity, shape.Stroke, hasSoftEdges));
            _list.Restore();
        }
    }

    // Draws the symbols at the corners of a line, such as arrowheads.
    private void DrawMarkers(SvgShape shape, SvgPaintContext context)
    {
        foreach (var place in SvgMarkerPlacer.Find(_scene, shape))
        {
            _list.Save();
            _list.Transform(place.Transform);
            if (place.Clip is { } clip)
            {
                _list.Clip(clip, false);
            }

            var outerTransform = context.Paints?.Transform ?? Matrix3x2.Identity;
            FindPainter(place.Scene).Draw(place.Content, context.WithPaints(CreatePaints(shape, context, place.Transform * outerTransform)));
            _list.Restore();
        }
    }

    // Draws the elements of another file into the same list.
    public SvgPainter FindPainter(SvgScene scene)
    {
        return scene == _scene
            ? this
            : new SvgPainter(_list, (SvgPaintScene)scene);
    }
}
