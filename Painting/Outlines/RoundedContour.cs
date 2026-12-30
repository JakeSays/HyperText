// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Outlines;

// A line with right angles after its corners became quarters of ellipses.
internal sealed class RoundedContour
{
    private readonly RightAngleContour _contour;

    // Where the straight parts between the corners start and end
    private readonly Vector2[] _starts;
    private readonly Vector2[] _ends;

    public RoundedContour(RightAngleContour contour, CornerRadii convexRadii, CornerRadii concaveRadii)
    {
        _contour = contour;
        var count = contour.Corners.Length;
        _starts = new Vector2[count];
        _ends = new Vector2[count];
        for (var i = 0; i < count; i++)
        {
            var start = contour.Corners[i];
            var end = contour.GetNext(i);
            var length = Vector2.Distance(start, end);
            var direction = (end - start) / length;
            var firstRadius = FindLength(contour.FindRadius(i, convexRadii, concaveRadii), direction);
            var secondRadius = FindLength(contour.FindRadius((i + 1) % count, convexRadii, concaveRadii), direction);
            var sum = firstRadius + secondRadius;
            if (sum > length)
            {
                // Both corners become smaller, so that they fit.
                firstRadius = MathF.Floor(firstRadius * length / sum);
                secondRadius = MathF.Floor(secondRadius * length / sum);
            }

            _starts[i] = start + (direction * firstRadius);
            _ends[i] = end - (direction * secondRadius);
        }
    }

    public void AddTo(PaintPathBuilder path)
    {
        path.MoveTo(_ends[^1]);
        for (var i = 0; i < _starts.Length; i++)
        {
            path.ArcTo(_contour.Corners[i], _starts[i]);
            path.LineTo(_ends[i]);
        }

        path.Close();
    }

    // One straight part with the corners at both ends. They can be too short to fill the place up to the next part, so the path is a bit
    // longer than necessary.
    public PaintPath CreatePart(int index, int extension)
    {
        var path = new PaintPathBuilder();
        var next = (index + 1) % _starts.Length;
        var firstCorner = _contour.Corners[index];
        var secondCorner = _contour.Corners[next];
        var previousEnd = index == 0
            ? _ends[^1]
            : _ends[index - 1];
        if (previousEnd == _starts[index])
        {
            path.MoveTo(MoveAway(_starts[index], secondCorner, extension));
        }
        else
        {
            path.MoveTo(MoveAway(previousEnd, firstCorner, extension));
            path.LineTo(previousEnd);
            path.ArcTo(firstCorner, _starts[index]);
        }

        if (_ends[index] == _starts[next])
        {
            path.LineTo(MoveAway(_ends[index], firstCorner, extension));
        }
        else
        {
            path.LineTo(_ends[index]);
            path.ArcTo(secondCorner, _starts[next]);
            path.LineTo(MoveAway(_starts[next], secondCorner, extension));
        }

        return path.Build();
    }

    private static float FindLength(Vector2 radius, Vector2 direction)
    {
        return direction.X == 0
            ? radius.Y
            : radius.X;
    }

    private static Vector2 MoveAway(Vector2 point, Vector2 other, float distance)
    {
        return point == other
            ? point
            : point + (Vector2.Normalize(point - other) * distance);
    }
}
