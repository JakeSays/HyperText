// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Planes;

// The visible area of a plane as the user sees it, or a part of it. The points still have their
// depth.
internal sealed class PlanePolygon
{
    // How thick a plane is. A point at a smaller distance is on the plane.
    private const float Thickness = 0.05f;
    private const int MinimumPointCount = 3;

    private readonly ImmutableArray<Vector3> _points;

    // The same area with a margin around it, because edges with soft pixels are a bit larger
    private readonly ImmutableArray<Vector3> _outerPoints;
    private readonly Vector3 _normal;

    // The number of the plane in the usual order of drawing
    public int PlaneIndex { get; }

    // Whether another plane cut this one, so that only a part of its content is in this area.
    public bool IsPart { get; }

    // Whether the front of the plane points to the user.
    public bool ShowsFront => _normal.Z > 0;

    private PlanePolygon(int planeIndex, ImmutableArray<Vector3> points, ImmutableArray<Vector3> outerPoints, Vector3 normal, bool isPart)
    {
        _points = points;
        _outerPoints = outerPoints;
        _normal = normal;
        PlaneIndex = planeIndex;
        IsPart = isPart;
    }

    // The bounds are the area of the content on the plane, and the matrix leads to the plane of the
    // container. The result is null if nothing of the plane is visible, because it is behind the
    // user or only its edge points to them.
    public static PlanePolygon? Create(int planeIndex, Matrix4x4 matrix, PaintRect bounds)
    {
        const float MinimumTilt = 1e-5f;
        var points = Project(bounds, matrix);
        if (points.Length < MinimumPointCount)
        {
            return null;
        }

        var normal = FindNormal(points, Vector3.TransformNormal(Vector3.UnitZ, matrix));
        return MathF.Abs(normal.Z) < MinimumTilt
            ? null
            : new PlanePolygon(planeIndex, points, Enlarge(points, normal), normal, false);
    }

    // The corners of the area in the plane of the container. The content of the plane outside
    // them belongs to another polygon.
    public Vector2[] FindCorners()
    {
        var corners = new Vector2[_outerPoints.Length];
        for (var i = 0; i < corners.Length; i++)
        {
            corners[i] = new Vector2(_outerPoints[i].X, _outerPoints[i].Y);
        }

        return corners;
    }

    // Finds the side of this plane where another polygon is. If it is on both sides, this cuts it
    // into two parts.
    public PlaneSide Compare(PlanePolygon other, bool allowsCut, out PlanePolygon? front, out PlanePolygon? back)
    {
        front = null;
        back = null;
        var highest = 0f;
        var lowest = 0f;
        foreach (var point in other._points)
        {
            var distance = FindDistance(point);
            highest = MathF.Max(highest, distance);
            lowest = MathF.Min(lowest, distance);
        }

        if (highest <= Thickness && lowest >= -Thickness)
        {
            return PlaneSide.Same;
        }

        if (lowest >= -Thickness)
        {
            return PlaneSide.Front;
        }

        if (highest <= Thickness)
        {
            return PlaneSide.Back;
        }

        if (allowsCut)
        {
            front = Cut(other, 1);
            back = Cut(other, -1);
        }

        if (front is not null && back is not null)
        {
            return PlaneSide.Both;
        }

        return highest >= -lowest
            ? PlaneSide.Front
            : PlaneSide.Back;
    }

    // The sign decides about the side that remains.
    private PlanePolygon? Cut(PlanePolygon other, float sign)
    {
        var points = Cut(other._points, sign);
        var outerPoints = Cut(other._outerPoints, sign);
        return points.Length < MinimumPointCount || outerPoints.Length < MinimumPointCount
            ? null
            : new PlanePolygon(other.PlaneIndex, points, outerPoints, other._normal, true);
    }

    private ImmutableArray<Vector3> Cut(ImmutableArray<Vector3> points, float sign)
    {
        var result = ImmutableArray.CreateBuilder<Vector3>(points.Length + 1);
        for (var i = 0; i < points.Length; i++)
        {
            var point = points[i];
            var next = points[(i + 1) % points.Length];
            var distance = FindDistance(point) * sign;
            var nextDistance = FindDistance(next) * sign;
            if (distance >= 0)
            {
                result.Add(point);
            }

            if ((distance > 0 && nextDistance < 0) || (distance < 0 && nextDistance > 0))
            {
                result.Add(Vector3.Lerp(point, next, distance / (distance - nextDistance)));
            }
        }

        return result.DrainToImmutable();
    }

    private float FindDistance(Vector3 point)
    {
        return Vector3.Dot(point - _points[0], _normal);
    }

    // The corners of the visible part of a rectangle on the plane. Another part can be behind the
    // user.
    private static ImmutableArray<Vector3> Project(PaintRect rect, Matrix4x4 matrix)
    {
        // The smallest distance from the user, relative to that of the container
        const float MinimumDistance = 1e-3f;
        Span<Vector4> corners =
        [
            Vector4.Transform(new Vector4(rect.TopLeft, 0, 1), matrix),
            Vector4.Transform(new Vector4(rect.TopRight, 0, 1), matrix),
            Vector4.Transform(new Vector4(rect.BottomRight, 0, 1), matrix),
            Vector4.Transform(new Vector4(rect.BottomLeft, 0, 1), matrix),
        ];
        var points = ImmutableArray.CreateBuilder<Vector3>(corners.Length + 1);
        for (var i = 0; i < corners.Length; i++)
        {
            var corner = corners[i];
            var next = corners[(i + 1) % corners.Length];
            if (corner.W >= MinimumDistance)
            {
                points.Add(Divide(corner));
            }

            if ((corner.W >= MinimumDistance) != (next.W >= MinimumDistance))
            {
                points.Add(Divide(Vector4.Lerp(corner, next, (MinimumDistance - corner.W) / (next.W - corner.W))));
            }
        }

        return points.DrainToImmutable();
    }

    private static Vector3 Divide(Vector4 point)
    {
        return new Vector3(point.X, point.Y, point.Z) / point.W;
    }

    // The direction decides about the front of the plane.
    private static Vector3 FindNormal(ImmutableArray<Vector3> points, Vector3 direction)
    {
        var half = points.Length / 2;
        var normal = Vector3.Zero;
        for (var i = 1; i + half < points.Length; i++)
        {
            normal += Vector3.Cross(points[i] - points[0], points[i + half] - points[0]);
        }

        var length = normal.Length();
        if (length == 0)
        {
            return Vector3.Zero;
        }

        return Vector3.Dot(direction, normal) < 0
            ? normal / -length
            : normal / length;
    }

    // A rectangle around the area, whose corners are on the same plane
    private static ImmutableArray<Vector3> Enlarge(ImmutableArray<Vector3> points, Vector3 normal)
    {
        const float Margin = 2;
        var minimum = points[0];
        var maximum = points[0];
        foreach (var point in points)
        {
            minimum = Vector3.Min(minimum, point);
            maximum = Vector3.Max(maximum, point);
        }

        var rect = new PaintRect(minimum.X, minimum.Y, maximum.X, maximum.Y).Expand(Margin);
        return [Lift(rect.TopLeft), Lift(rect.TopRight), Lift(rect.BottomRight), Lift(rect.BottomLeft)];

        Vector3 Lift(Vector2 point)
        {
            var distance = point - new Vector2(points[0].X, points[0].Y);
            return new Vector3(point, points[0].Z - (((distance.X * normal.X) + (distance.Y * normal.Y)) / normal.Z));
        }
    }
}
