// Copyright 2006 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;

namespace HyperText.Layout.Paths;

// A curve with one control point and a weight. With the right weight, it is a part of an ellipse.
internal readonly struct ConicCurve : IStrokedCurve
{
    // The weight for a quarter of an ellipse: the cosine of 45 degrees
    public const float QuarterWeight = 0.707106781f;

    public Vector2 Start { get; }

    public Vector2 Control { get; }

    public Vector2 End { get; }

    public float Weight { get; }

    public ConicCurve(Vector2 start, Vector2 control, Vector2 end, float weight)
    {
        Start = start;
        Control = control;
        End = end;
        Weight = weight > 0 && float.IsFinite(weight)
            ? weight
            : 1;
    }

    public Vector2 Evaluate(float position)
    {
        var weightedControl = Control * Weight;
        var a = End - (2 * weightedControl) + Start;
        var b = 2 * (weightedControl - Start);
        var numerator = (((a * position) + b) * position) + Start;
        var slope = 2 * (Weight - 1);
        var denominator = (((-slope * position) + slope) * position) + 1;
        return numerator / denominator;
    }

    // The derivative is zero at an end that is also the control point, so the direction of the
    // whole curve replaces it.
    public Vector2 FindTangent(float position)
    {
        if ((position == 0 && Start == Control) || (position == 1 && Control == End))
        {
            return End - Start;
        }

        var distance = End - Start;
        var c = Weight * (Control - Start);
        var a = (Weight * distance) - distance;
        var b = distance - c - c;
        return (((a * position) + b) * position) + c;
    }

    public Vector2 FindPoint(float position, out Vector2 direction)
    {
        direction = FindTangent(position);
        if (direction == Vector2.Zero)
        {
            direction = End - Start;
        }

        return Evaluate(position);
    }

    // The positions where the curve starts to go back, in one or in both directions. The result is
    // their number.
    public int FindExtremes(Span<float> positions)
    {
        var distance = End - Start;
        var c = Weight * (Control - Start);
        var a = (Weight * distance) - distance;
        var b = distance - (2 * c);
        var count = PolynomialSolver.SolveQuadratic(a.X, b.X, c.X, positions);
        return count + PolynomialSolver.SolveQuadratic(a.Y, b.Y, c.Y, positions[count..]);
    }

    // A part of a circle between two directions from its center, with a curve for each quarter. The
    // directions have the length one. The list is empty if both directions are the same.
    public static List<ConicCurve> CreateArc(Vector2 start, Vector2 end, bool isClockwise, Vector2 center, float radius)
    {
        // First, the arc starts at the right and goes clockwise.
        ReadOnlySpan<Vector2> corners = [new(1, 0), new(1, 1), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1), new(0, -1), new(1, -1)];
        var curves = new List<ConicCurve>();
        var x = Vector2.Dot(start, end);
        var y = VectorMath.FindDeterminant(start, end);
        if (!isClockwise)
        {
            y = -y;
        }

        if (VectorMath.IsNearlyZero(y) && x > 0 && y >= 0)
        {
            return curves;
        }

        var quarterCount = CountQuarters(x, y);
        for (var i = 0; i < quarterCount; i++)
        {
            curves.Add(new ConicCurve(corners[2 * i], corners[(2 * i) + 1], corners[(2 * i) + 2], QuarterWeight));
        }

        // The rest is shorter than a quarter.
        var last = corners[2 * quarterCount];
        var cosine = Vector2.Dot(last, new Vector2(x, y));
        if (float.IsNaN(cosine))
        {
            curves.Clear();
            return curves;
        }

        if (cosine < 1)
        {
            // The weight is the cosine of half of the angle, and the distance of the control point
            // from the center follows from it.
            var weight = MathF.Sqrt((1 + cosine) / 2);
            var control = new Vector2(last.X + x, last.Y + y);
            VectorMath.ChangeLength(ref control, 1 / weight);
            if (!VectorMath.AreNearlyEqual(last, control))
            {
                curves.Add(new ConicCurve(last, control, new Vector2(x, y), weight));
            }
        }

        var direction = isClockwise
            ? 1
            : -1;
        var horizontal = start * radius;
        var vertical = new Vector2(-start.Y, start.X) * direction * radius;
        for (var i = 0; i < curves.Count; i++)
        {
            var curve = curves[i];
            curves[i] = new ConicCurve(Turn(curve.Start), Turn(curve.Control), Turn(curve.End), curve.Weight);
        }

        return curves;

        Vector2 Turn(Vector2 point)
        {
            return (point.X * horizontal) + (point.Y * vertical) + center;
        }
    }

    // How many whole quarters are between the direction to the right and another one, clockwise.
    private static int CountQuarters(float x, float y)
    {
        if (y == 0)
        {
            return 2;
        }

        if (x == 0)
        {
            return y > 0
                ? 1
                : 3;
        }

        var count = y < 0
            ? 2
            : 0;
        return (x < 0) == (y < 0)
            ? count
            : count + 1;
    }
}
