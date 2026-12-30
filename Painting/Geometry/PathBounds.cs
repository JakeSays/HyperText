// Copyright 2006 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;

namespace HyperText.Painting.Geometry;

// Finds the smallest rectangle around a path. The points that only bend a curve do not count.
internal sealed class PathBounds
{
    // The weight of the middle point of a quarter of a circle
    private const float ArcWeight = 0.70710678f;

    private Vector2 _minimum = new(float.PositiveInfinity);
    private Vector2 _maximum = new(float.NegativeInfinity);

    private PathBounds()
    {
    }

    public static PaintRect Find(PaintPath path)
    {
        var bounds = new PathBounds();
        var current = Vector2.Zero;
        var start = Vector2.Zero;
        var index = 0;
        foreach (var command in path.Commands)
        {
            var count = PathCommands.GetPointCount(command);
            var points = path.Points.AsSpan(index, count);
            index += count;
            switch (command)
            {
                case PathCommand.Move:
                    start = points[0];
                    bounds.Add(points[0]);
                    break;
                case PathCommand.Line:
                    bounds.Add(points[0]);
                    break;
                case PathCommand.Curve:
                    bounds.AddCurve(current, points[0], points[1], points[2]);
                    break;
                case PathCommand.Arc:
                    bounds.AddArc(current, points[0], points[1]);
                    break;
                case PathCommand.Close:
                    current = start;
                    continue;
                default:
                    throw new InvalidOperationException($"The command '{command}' is not defined.");
            }

            current = points[^1];
        }

        return path.Points.IsEmpty
            ? default
            : new PaintRect(bounds._minimum.X, bounds._minimum.Y, bounds._maximum.X, bounds._maximum.Y);
    }

    private void Add(Vector2 point)
    {
        _minimum = Vector2.Min(_minimum, point);
        _maximum = Vector2.Max(_maximum, point);
    }

    private void AddCurve(Vector2 start, Vector2 control1, Vector2 control2, Vector2 end)
    {
        Add(end);

        // The derivative is a quadratic equation for each direction.
        var a = end - start + (3 * (control1 - control2));
        var b = 2 * (start - (2 * control1) + control2);
        var c = control1 - start;
        foreach (var position in (ReadOnlySpan<ImmutableArray<float>>)[Solve(a.X, b.X, c.X), Solve(a.Y, b.Y, c.Y)])
        {
            foreach (var t in position)
            {
                var rest = 1 - t;
                Add((rest * rest * rest * start) + (3 * rest * rest * t * control1) + (3 * rest * t * t * control2) + (t * t * t * end));
            }
        }
    }

    private void AddArc(Vector2 start, Vector2 corner, Vector2 end)
    {
        Add(end);
        var distance = end - start;
        var weightedCorner = ArcWeight * (corner - start);
        var a = (ArcWeight * distance) - distance;
        var b = distance - (2 * weightedCorner);
        var c = weightedCorner;
        foreach (var position in (ReadOnlySpan<ImmutableArray<float>>)[Solve(a.X, b.X, c.X), Solve(a.Y, b.Y, c.Y)])
        {
            foreach (var t in position)
            {
                var rest = 1 - t;
                var middle = 2 * ArcWeight * t * rest;
                Add(((rest * rest * start) + (middle * corner) + (t * t * end)) / ((rest * rest) + middle + (t * t)));
            }
        }
    }

    // The solutions of a quadratic equation that are between zero and one
    private static ImmutableArray<float> Solve(float a, float b, float c)
    {
        if (a == 0)
        {
            return b == 0
                ? []
                : Limit(-c / b, float.NaN);
        }

        var discriminant = ((double)b * b) - (4 * (double)a * c);
        if (discriminant < 0)
        {
            return [];
        }

        // This form avoids the difference of two nearly equal numbers.
        var root = Math.Sqrt(discriminant);
        var q = b < 0
            ? -(b - root) / 2
            : -(b + root) / 2;
        return Limit((float)(q / a), (float)(c / q));
    }

    private static ImmutableArray<float> Limit(float first, float second)
    {
        var isFirstInside = first is > 0 and < 1;
        var isSecondInside = second is > 0 and < 1;
        if (isFirstInside)
        {
            return isSecondInside
                ? [first, second]
                : [first];
        }

        return isSecondInside
            ? [second]
            : [];
    }
}
