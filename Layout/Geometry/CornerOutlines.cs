// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Paths;

namespace HyperText.Layout.Geometry;

// Connects the corners of a box to a line around it.
internal static class CornerOutlines
{
    // The outline of an area with any corners. The painter has a function of its own for this,
    // which keeps the curves.
    public static PaintPath CreatePath(RoundedRect shape)
    {
        if (shape.Path is not null)
        {
            return shape.Path;
        }

        if (!shape.NeedsPath)
        {
            return PaintPath.CreateRounded(shape);
        }

        return FindMissingAreas(shape) is { } missingAreas
            ? AreaCutter.Subtract(PaintPath.CreateRectangle(shape.Rect), missingAreas)
            : CreateOutline(shape);
    }

    // The parts of the rectangle that the corners cut off, or null if the area has the corners of
    // the border itself. Inside or outside of the border, these parts can overlap each other.
    public static List<PaintPath>? FindMissingAreas(RoundedRect shape)
    {
        if (FindOrigin(shape) is not { } curves)
        {
            return null;
        }

        var areas = new List<PaintPath>();
        Visit(shape, curves, (corner, origin, start, end) =>
        {
            if (corner.FindMissingArea(origin, start, end) is { } area)
            {
                areas.Add(area);
            }
        });
        return areas;
    }

    // The line around an area whose corners do not overlap each other
    public static PaintPath CreateOutline(RoundedRect shape)
    {
        var corners = new List<BoxCorner>();
        if (FindOrigin(shape) is { } curves)
        {
            Visit(shape, curves, (corner, origin, start, end) => corners.Add(corner.AlignTo(origin, start, end)));
        }
        else
        {
            var usualCorners = BoxCorner.CreateAll(shape.Rect, shape.Radii, shape.Curves);
            corners.AddRange([usualCorners[1], usualCorners[2], usualCorners[3], usualCorners[0]]);
        }

        return Connect(corners);
    }

    // The line for the property "offset-path". It starts after the corner at the top left, like
    // that around a box with round corners.
    public static PaintPath CreateMotionPath(RoundedRect shape)
    {
        var corners = BoxCorner.CreateAll(shape.Rect, shape.Radii, shape.Curves);
        return Connect([corners[1], corners[2], corners[3], corners[0]], corners[0].End);
    }

    // The curves of a border if the area has another place or size than that, or null
    private static CornerCurves? FindOrigin(RoundedRect shape)
    {
        return shape.Curves is { } curves && (curves.OriginRect != shape.Rect || !curves.OriginRadii.Equals(shape.Radii))
            ? curves
            : null;
    }

    // Calls the method for each corner of the area, together with the same corner of the border and
    // the distances between the edges of both. The order decides where the line around the result
    // starts, which matters for dashes.
    private static void Visit(RoundedRect shape, CornerCurves curves, Action<BoxCorner, BoxCorner, float, float> visitCorner)
    {
        var rect = shape.Rect;
        var origin = curves.OriginRect;
        var corners = BoxCorner.CreateAll(rect, shape.Radii, curves);
        var originCorners = BoxCorner.CreateAll(origin, curves.OriginRadii, curves);
        var left = rect.Left - origin.Left;
        var top = rect.Top - origin.Top;
        var right = origin.Right - rect.Right;
        var bottom = origin.Bottom - rect.Bottom;
        visitCorner(corners[1], originCorners[1], top, right);
        visitCorner(corners[2], originCorners[2], right, bottom);
        visitCorner(corners[3], originCorners[3], bottom, left);
        visitCorner(corners[0], originCorners[0], left, top);
    }

    // The line starts at the first corner or at another point before it.
    private static PaintPath Connect(List<BoxCorner> corners, Vector2? start = null)
    {
        var path = new PaintPathBuilder();
        path.MoveTo(start ?? corners[0].Start);
        foreach (var corner in corners)
        {
            corner.AddTo(path);
        }

        path.Close();
        return path.Build();
    }
}
