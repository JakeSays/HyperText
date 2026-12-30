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
using HyperText.Painting.Display;
using HyperText.Painting.Effects;
using HyperText.Painting.Geometry;
using HyperText.Painting.Layers;
using HyperText.Painting.Outlines;
using HyperText.Painting.Pages;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// Draws the shapes of SVG images.
internal sealed class SvgPainter
{
    private readonly DisplayListBuilder _list;
    private readonly SvgScene _scene;
    private readonly SvgFillFactory _fills;
    private readonly SvgTextPainter _texts;

    public EffectPainter Effects { get; }

    public SvgPainter(DisplayListBuilder list, SvgScene scene)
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

    // Draws some letters again with the colors for selected text. The current coordinates are those of the line with the letters.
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
                if (image.IsVisible && !innerContext.HasOnlyShapes && image.CreateStep() is { } step)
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
        if (!context.HasOnlyShapes && node is not SvgForeignObject && OutlinePainter.IsVisible(node.Style))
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

        // The path has the coordinates of the screen, so that its transformation does not change the line.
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
        var style = shape.Style.Shape;
        if (!shape.AllowsMarkers || (SvgPaints.IsNone(style.MarkerStart) && SvgPaints.IsNone(style.MarkerMid) && SvgPaints.IsNone(style.MarkerEnd)))
        {
            return;
        }

        var start = FindMarker(shape, style.MarkerStart);
        var middle = FindMarker(shape, style.MarkerMid);
        var end = FindMarker(shape, style.MarkerEnd);
        if (start is null && middle is null && end is null)
        {
            return;
        }

        var positions = shape.FindMarkerPositions();
        for (var i = 0; i < positions.Count; i++)
        {
            // The only point of a path counts as its end.
            if (i == positions.Count - 1)
            {
                DrawMarker(shape, end, positions[i], false, context);
            }
            else if (i == 0)
            {
                DrawMarker(shape, start, positions[i], true, context);
            }
            else
            {
                DrawMarker(shape, middle, positions[i], false, context);
            }
        }
    }

    // An empty view box hides the symbol.
    private SvgReference<SvgMarkerElement>? FindMarker(SvgShape shape, CssValue value)
    {
        return value is CssUrlValue url
            && _scene.References.FindResource<SvgMarkerElement>(shape.Element, url) is { } marker
            && !SvgViewBoxes.IsEmpty(marker.Element.ViewBox)
            ? marker
            : null;
    }

    private void DrawMarker(SvgShape shape, SvgReference<SvgMarkerElement>? reference, SvgMarkerPosition position, bool isStart, SvgPaintContext context)
    {
        if (reference is not { Element: var marker, Scene: var scene })
        {
            return;
        }

        const float HalfTurn = 180;
        var content = scene.GetContent(marker);
        var angle = marker.OrientationKind switch
        {
            SvgMarkerOrientation.Angle => (float)marker.OrientationAngle.Degrees,
            SvgMarkerOrientation.Auto => position.Angle,
            SvgMarkerOrientation.AutoStartReverse => isStart
                ? position.Angle + HalfTurn
                : position.Angle,
            _ => throw new InvalidOperationException("The orientation is not defined."),
        };
        var scale = marker.MarkerUnits is SvgMarkerUnits.StrokeWidth
            ? shape.FindMarkerScale()
            : 1;
        var reader = new SvgLengthReader(scene.Styles, marker, content.Style, content.Viewport);
        var center = new Vector2(reader.Read("refX", SvgAxis.Horizontal), reader.Read("refY", SvgAxis.Vertical));
        var transform = Matrix3x2.CreateTranslation(-Vector2.Transform(center, content.Transform))
            * Matrix3x2.CreateScale(scale)
            * Matrix3x2.CreateRotation(float.DegreesToRadians(angle))
            * Matrix3x2.CreateTranslation(position.Point);
        _list.Save();
        _list.Transform(transform);
        if (content.Style.Box.OverflowX is CssValueKeyword.Hidden or CssValueKeyword.Clip or CssValueKeyword.Scroll)
        {
            var size = scene.FindMarkerSize(marker);
            _list.Clip(new PaintRect(0, 0, size.X, size.Y), false);
        }

        var outerTransform = context.Paints?.Transform ?? Matrix3x2.Identity;
        FindPainter(scene).Draw(content, context.WithPaints(CreatePaints(shape, context, transform * outerTransform)));
        _list.Restore();
    }

    // Draws the elements of another file into the same list.
    public SvgPainter FindPainter(SvgScene scene)
    {
        return scene == _scene
            ? this
            : new SvgPainter(_list, scene);
    }
}
