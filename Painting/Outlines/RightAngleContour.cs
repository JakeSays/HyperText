// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Outlines;

// A closed line that only consists of horizontal and vertical parts. It goes clockwise around an
// area, and in the other direction around a hole. Each part has the index of the corner where it
// starts.
internal sealed class RightAngleContour
{
    // Fewer corners do not surround anything.
    private const int MinimumCornerCount = 4;

    public ImmutableArray<Vector2> Corners { get; }

    private RightAngleContour(ImmutableArray<Vector2> corners)
    {
        Corners = corners;
    }

    // Leaves out all points where the line does not turn. The result is null if nothing is inside
    // of the line.
    public static RightAngleContour? Create(List<Vector2> points)
    {
        var corners = new List<Vector2>();
        for (var i = 0; i < points.Count; i++)
        {
            var previous = points[(i + points.Count - 1) % points.Count];
            var next = points[(i + 1) % points.Count];
            if (!IsStraight(previous, points[i], next))
            {
                corners.Add(points[i]);
            }
        }

        if (corners.Count < MinimumCornerCount)
        {
            return null;
        }

        if (corners[0] != points[0])
        {
            // The first point was in the middle of the last part.
            corners.Insert(0, corners[^1]);
            corners.RemoveAt(corners.Count - 1);
        }

        return new RightAngleContour([.. corners]);
    }

    public Vector2 GetPrevious(int index)
    {
        return Corners[(index + Corners.Length - 1) % Corners.Length];
    }

    public Vector2 GetNext(int index)
    {
        return Corners[(index + 1) % Corners.Length];
    }

    // The same line closer to the inside of the area
    public RightAngleContour Shrink(int distance)
    {
        var corners = ImmutableArray.CreateBuilder<Vector2>(Corners.Length);
        for (var i = 0; i < Corners.Length; i++)
        {
            var corner = Corners[i];
            var before = Vector2.Normalize(corner - GetPrevious(i));
            var after = Vector2.Normalize(GetNext(i) - corner);
            corners.Add(corner + ((TurnInside(before) + TurnInside(after)) * distance));
        }

        return new RightAngleContour(corners.MoveToImmutable());
    }

    // Finds the radius for a corner. The corners of a rectangle use the first radii. All others,
    // for example where a short line of text meets a longer one, use the second radii.
    public Vector2 FindRadius(int index, CornerRadii convexRadii, CornerRadii concaveRadii)
    {
        var previous = GetPrevious(index);
        var corner = Corners[index];
        var next = GetNext(index);
        var isConvex = Vector2.Dot(TurnInside(corner - previous), next - corner) > 0;
        var radii = isConvex
            ? convexRadii
            : concaveRadii;
        var isAtLeft = float.Max(previous.X, next.X) > corner.X;
        var isAtTop = float.Max(previous.Y, next.Y) > corner.Y;
        if (isAtTop)
        {
            return isAtLeft
                ? radii.TopLeft
                : radii.TopRight;
        }

        return isAtLeft
            ? radii.BottomLeft
            : radii.BottomRight;
    }

    // Whether a part of the line is at the top or at the left of the area.
    public bool IsTopOrLeft(int index)
    {
        var start = Corners[index];
        var end = GetNext(index);
        return start.X < end.X || start.Y > end.Y;
    }

    // The inside of the area is always on the right of the line.
    private static Vector2 TurnInside(Vector2 direction)
    {
        return new Vector2(-direction.Y, direction.X);
    }

    private static bool IsStraight(Vector2 previous, Vector2 point, Vector2 next)
    {
        return (previous.X == point.X && point.X == next.X) || (previous.Y == point.Y && point.Y == next.Y);
    }
}
