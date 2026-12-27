// Copyright 2009 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Skia;

namespace Std.Html.Painting.Pages;

// The place of the mouse. It covers a whole pixel of the screen, which can have any size inside of a transformed box.
internal sealed class HitPoint
{
    // The corners of the pixel, in the order around it
    private readonly ImmutableArray<Vector2> _corners;
    private readonly PaintRect _bounds;
    private readonly bool _isUpright;

    // The exact place
    public Vector2 Point { get; }

    private HitPoint(Vector2 point, ImmutableArray<Vector2> corners)
    {
        Point = point;
        _corners = corners;
        var minimum = corners[0];
        var maximum = corners[0];
        foreach (var corner in corners)
        {
            minimum = Vector2.Min(minimum, corner);
            maximum = Vector2.Max(maximum, corner);
        }

        _bounds = new PaintRect(minimum.X, minimum.Y, maximum.X, maximum.Y);
        _isUpright = IsUpright(corners[0], corners[1]) && IsUpright(corners[1], corners[2]);
    }

    public static HitPoint Create(Vector2 point)
    {
        var x = MathF.Floor(point.X);
        var y = MathF.Floor(point.Y);
        return new HitPoint(point, [new(x, y), new(x + 1, y), new(x + 1, y + 1), new(x, y + 1)]);
    }

    public HitPoint Move(Vector2 distance)
    {
        return new HitPoint(Point + distance, [.. _corners.Select(corner => corner + distance)]);
    }

    // The same place in the coordinates of a shape. The pixel only stays exact if it becomes smaller.
    public HitPoint Transform(Matrix3x2 matrix)
    {
        if (matrix.IsIdentity)
        {
            return this;
        }

        // A pixel that only turns around or moves does not become smaller, but the calculation is not exact.
        const float SmallestWholeSize = 0.9999f;
        var point = Vector2.Transform(Point, matrix);
        var bounds = _bounds.Transform(matrix);
        var isSmaller = bounds.Width < SmallestWholeSize || bounds.Height < SmallestWholeSize;
        bounds = bounds.RoundToLayoutUnits();
        return isSmaller
            ? new HitPoint(point, [bounds.TopLeft, bounds.TopRight, bounds.BottomRight, bounds.BottomLeft])
            : Create(point);
    }

    // The same place in the coordinates of a transformed box. The result is null if the user looks at the edge of the box, or if
    // the box is behind the user there.
    public HitPoint? TransformBack(Matrix4x4 matrix)
    {
        // The box is flat, so only the points in its area matter.
        matrix.M13 = 0;
        matrix.M23 = 0;
        matrix.M43 = 0;
        matrix.M31 = 0;
        matrix.M32 = 0;
        matrix.M33 = 1;
        matrix.M34 = 0;
        if (!Matrix4x4.Invert(matrix, out var inverse) || !Project(Point, inverse, out var point))
        {
            return null;
        }

        var corners = ImmutableArray.CreateBuilder<Vector2>(_corners.Length);
        foreach (var corner in _corners)
        {
            if (!Project(corner, inverse, out var place))
            {
                return null;
            }

            corners.Add(place);
        }

        return new HitPoint(point, corners.MoveToImmutable());
    }

    // Whether the area contains a part of the pixel.
    public bool Touches(PaintRect rect)
    {
        if (rect.IsEmpty || !rect.Intersects(_bounds))
        {
            return false;
        }

        var isInside = rect.Left <= _bounds.Left && rect.Top <= _bounds.Top && rect.Right >= _bounds.Right && rect.Bottom >= _bounds.Bottom;
        if (_isUpright || isInside)
        {
            return true;
        }

        // The pixel and the area are apart if the line along one side of the pixel separates them.
        for (var i = 0; i < _corners.Length; i++)
        {
            var direction = _corners[(i + 1) % _corners.Length] - _corners[i];
            if (IsSeparated(rect, new Vector2(-direction.Y, direction.X)))
            {
                return false;
            }
        }

        return true;
    }

    // Whether the area contains the middle of the pixel. If the corners are not round, a part of the pixel is enough.
    public bool Touches(RoundedRect shape)
    {
        return Touches(shape.Rect) && (!shape.IsRounded || SkiaPaths.Contains(PaintPath.CreateRounded(shape), _bounds.Center));
    }

    private bool IsSeparated(PaintRect rect, Vector2 axis)
    {
        FindRange([rect.TopLeft, rect.TopRight, rect.BottomRight, rect.BottomLeft], axis, out var rectMinimum, out var rectMaximum);
        FindRange(_corners.AsSpan(), axis, out var minimum, out var maximum);
        return rectMaximum <= minimum || maximum <= rectMinimum;
    }

    private static void FindRange(ReadOnlySpan<Vector2> points, Vector2 axis, out float minimum, out float maximum)
    {
        minimum = float.PositiveInfinity;
        maximum = float.NegativeInfinity;
        foreach (var point in points)
        {
            var place = Vector2.Dot(point, axis);
            minimum = float.Min(minimum, place);
            maximum = float.Max(maximum, place);
        }
    }

    private static bool Project(Vector2 point, Matrix4x4 matrix, out Vector2 result)
    {
        var place = Vector4.Transform(new Vector4(point, 0, 1), matrix);
        result = new Vector2(place.X, place.Y) / place.W;
        return place.W > 0;
    }

    // Whether a side is horizontal or vertical. Tiny differences come from the calculation of a rotation.
    private static bool IsUpright(Vector2 start, Vector2 end)
    {
        const float Tolerance = 0.0001f;
        var distance = Vector2.Abs(end - start);
        return distance.X <= Tolerance || distance.Y <= Tolerance;
    }
}
