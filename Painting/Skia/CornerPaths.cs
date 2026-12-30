// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Skia;

// Creates the outline of a box whose corners are not simply round.
internal static class CornerPaths
{
    public static PaintPath Create(RoundedRect shape)
    {
        var rect = shape.Rect;
        var corners = BoxCorner.CreateAll(rect, shape.Radii, shape.Curves);
        if (shape.Curves is not { } curves || (curves.OriginRect == rect && curves.OriginRadii.Equals(shape.Radii)))
        {
            return Connect([corners[1], corners[2], corners[3], corners[0]]);
        }

        // Inside or outside of the border, each corner cuts off a part of the rectangle. These parts can overlap each other.
        var origin = curves.OriginRect;
        var originCorners = BoxCorner.CreateAll(origin, curves.OriginRadii, curves);
        var left = rect.Left - origin.Left;
        var top = rect.Top - origin.Top;
        var right = origin.Right - rect.Right;
        var bottom = origin.Bottom - rect.Bottom;
        (float Start, float End)[] distances = [(left, top), (top, right), (right, bottom), (bottom, left)];
        var missingAreas = new List<PaintPath>();
        var alignedCorners = new List<BoxCorner>();

        // The order decides where the line around the result starts. This matters for dashes.
        for (var count = 1; count <= corners.Length; count++)
        {
            var i = count % corners.Length;
            var (start, end) = distances[i];
            alignedCorners.Add(corners[i].AlignTo(originCorners[i], start, end));
            if (corners[i].FindMissingArea(originCorners[i], start, end) is { } area)
            {
                missingAreas.Add(area);
            }
        }

        return SkiaPaths.Subtract(PaintPath.CreateRectangle(rect), missingAreas) ?? Connect(alignedCorners);
    }

    // The same line for the property "offset-path". It starts after the corner at the top left, like that around a box with round corners.
    public static PaintPath CreateMotionPath(RoundedRect shape)
    {
        var corners = BoxCorner.CreateAll(shape.Rect, shape.Radii, shape.Curves);
        return Connect([corners[1], corners[2], corners[3], corners[0]], corners[0].End);
    }

    // A line around the box, starting at the first corner or at another point before it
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
