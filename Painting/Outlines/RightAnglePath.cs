// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Painting.Skia;

namespace HyperText.Painting.Outlines;

// The line around an area that consists of several rectangles, for example of a link that continues
// in the next line
internal sealed class RightAnglePath
{
    public ImmutableArray<RightAngleContour> Contours { get; }

    public bool IsEmpty => Contours.IsEmpty;

    // The area if it is a single rectangle, or null
    public PaintRect? Rectangle
    {
        get
        {
            const int CornerCount = 4;
            return Contours is [{ Corners.Length: CornerCount }]
                ? FindBounds()
                : null;
        }
    }

    private RightAnglePath(ImmutableArray<RightAngleContour> contours)
    {
        Contours = contours;
    }

    // The rectangles are on whole pixels. The first distance can be negative, and the second one
    // cannot.
    public static RightAnglePath Create(List<PaintRect> rects, int distance, int additionalDistance)
    {
        var expandedRects = rects.ConvertAll(rect => rect.Expand(LimitDistance(rect, distance)).Expand(additionalDistance));
        var contours = ImmutableArray.CreateBuilder<RightAngleContour>();
        foreach (var points in SkiaPaths.FindBoundary(expandedRects))
        {
            if (RightAngleContour.Create(points) is { } contour)
            {
                contours.Add(contour);
            }
        }

        return new RightAnglePath(contours.DrainToImmutable());
    }

    // An outline inside of a rectangle cannot go beyond its middle.
    public static EdgeWidths LimitDistance(PaintRect rect, int distance)
    {
        var horizontal = Math.Max(distance, -(int)rect.Width / 2);
        var vertical = Math.Max(distance, -(int)rect.Height / 2);
        return new EdgeWidths(vertical, horizontal, vertical, horizontal);
    }

    // The same line closer to the inside of the area
    public RightAnglePath Shrink(int distance)
    {
        return new RightAnglePath([.. Contours.Select(contour => contour.Shrink(distance))]);
    }

    public PaintPath ToPath()
    {
        var path = new PaintPathBuilder();
        foreach (var contour in Contours)
        {
            path.MoveTo(contour.Corners[0]);
            foreach (var corner in contour.Corners.AsSpan(1..))
            {
                path.LineTo(corner);
            }

            path.Close();
        }

        return path.Build();
    }

    public PaintPath Round(CornerRadii convexRadii, CornerRadii concaveRadii)
    {
        var path = new PaintPathBuilder();
        foreach (var contour in Contours)
        {
            new RoundedContour(contour, convexRadii, concaveRadii).AddTo(path);
        }

        return path.Build();
    }

    public PaintRect FindBounds()
    {
        var minimum = new Vector2(float.PositiveInfinity);
        var maximum = new Vector2(float.NegativeInfinity);
        foreach (var contour in Contours)
        {
            foreach (var corner in contour.Corners)
            {
                minimum = Vector2.Min(minimum, corner);
                maximum = Vector2.Max(maximum, corner);
            }
        }

        return new PaintRect(minimum.X, minimum.Y, maximum.X, maximum.Y);
    }
}
