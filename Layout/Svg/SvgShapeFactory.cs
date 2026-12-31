// Copyright (C) 2011 University of Szeged
// Copyright (C) 2011 Renata Hodovan <reni@webkit.org>
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Linq;
using System.Numerics;
using HyperText.Css.Shapes;
using HyperText.Dom.Geometry;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Svg;

// Creates the shapes of elements such as "circle".
internal static class SvgShapeFactory
{
    // The result is null if the element is not a shape.
    public static SvgShape? Create(SvgElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent, StyleEngine styles)
    {
        var reader = new SvgLengthReader(styles, element, style, viewport);
        switch (element)
        {
            case SvgRectangleElement:
                var rect = FindRect(style, reader);
                var rectangle = rect.IsEmpty
                    ? null
                    : CreateRectangle(rect, style, reader);
                return new SvgShape(element, style, viewport, parent, rectangle, rect);
            case SvgCircleElement:
            case SvgEllipseElement:
                var center = reader.Resolve(style.Geometry.Cx, style.Geometry.Cy);
                var radius = FindRadius(element, style, reader);
                var area = new PaintRect(center.X - radius.X, center.Y - radius.Y, center.X + radius.X, center.Y + radius.Y);
                var ellipse = area.IsEmpty
                    ? null
                    : PaintPath.CreateEllipse(area);
                return new SvgShape(element, style, viewport, parent, ellipse, area);
            case SvgLineElement:
                var start = new Vector2(reader.Read("x1", SvgAxis.Horizontal), reader.Read("y1", SvgAxis.Vertical));
                var end = new Vector2(reader.Read("x2", SvgAxis.Horizontal), reader.Read("y2", SvgAxis.Vertical));
                return new SvgShape(element, style, viewport, parent, PaintPath.CreateLines([start, end]));
            case SvgPolylineElement polyline:
                return new SvgShape(element, style, viewport, parent, CreateLines([.. polyline.Points.Select(Convert)], false));
            case SvgPolygonElement polygon:
                return new SvgShape(element, style, viewport, parent, CreateLines([.. polygon.Points.Select(Convert)], true));
            case SvgPathElement:
                var path = style.Geometry.D is CssPathValue { Segments: { IsEmpty: false } segments }
                    ? PaintPath.Create(SvgPathNormalizer.Normalize(segments))
                    : null;
                return new SvgShape(element, style, viewport, parent, path);
            default:
                return null;
        }
    }

    private static PaintPath? CreateLines(Vector2[] points, bool isClosed)
    {
        return points.Length == 0
            ? null
            : PaintPath.CreateLines(points, isClosed);
    }

    private static Vector2 Convert(DomPoint point)
    {
        return new Vector2((float)point.X, (float)point.Y);
    }

    private static PaintRect FindRect(ComputedStyle style, SvgLengthReader reader)
    {
        var origin = reader.Resolve(style.Geometry.X, style.Geometry.Y);
        var size = Vector2.Max(reader.Resolve(style.Box.Width, style.Box.Height), Vector2.Zero);
        return PaintRect.FromSize(origin.X, origin.Y, size.X, size.Y);
    }

    // If one radius of the corners is missing, it is the same as the other one. They never exceed
    // half of the size.
    private static PaintPath CreateRectangle(PaintRect rect, ComputedStyle style, SvgLengthReader reader)
    {
        var geometry = style.Geometry;
        var radii = reader.Resolve(geometry.Rx, geometry.Ry);
        if (geometry.Rx.IsAuto || radii.X < 0)
        {
            radii.X = float.Max(0, radii.Y);
        }

        if (geometry.Ry.IsAuto || radii.Y < 0)
        {
            radii.Y = radii.X;
        }

        radii = Vector2.Min(radii, new Vector2(rect.Width, rect.Height) / 2);
        return radii.X > 0 && radii.Y > 0
            ? PaintPath.CreateRounded(new RoundedRect(rect, new CornerRadii(radii)))
            : PaintPath.CreateRectangle(rect);
    }

    private static Vector2 FindRadius(SvgElement element, ComputedStyle style, SvgLengthReader reader)
    {
        var geometry = style.Geometry;
        if (element is SvgCircleElement)
        {
            return new Vector2(float.Max(0, reader.Resolve(geometry.R, SvgAxis.Diagonal)));
        }

        var radii = reader.Resolve(geometry.Rx, geometry.Ry);
        if (geometry.Rx.IsAuto || radii.X < 0)
        {
            radii.X = radii.Y;
        }
        else if (geometry.Ry.IsAuto || radii.Y < 0)
        {
            radii.Y = radii.X;
        }

        return Vector2.Max(radii, Vector2.Zero);
    }
}
