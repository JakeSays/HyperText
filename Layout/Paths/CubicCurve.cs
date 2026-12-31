// Copyright 2006 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace HyperText.Layout.Paths;

// A curve with two control points
internal readonly struct CubicCurve : IStrokedCurve
{
    public Vector2 Start { get; }

    public Vector2 Control1 { get; }

    public Vector2 Control2 { get; }

    public Vector2 End { get; }

    public CubicCurve(Vector2 start, Vector2 control1, Vector2 control2, Vector2 end)
    {
        Start = start;
        Control1 = control1;
        Control2 = control2;
        End = end;
    }

    public Vector2 Evaluate(float position)
    {
        var a = End + (3 * (Control1 - Control2)) - Start;
        var b = 3 * (Control2 - (2 * Control1) + Start);
        var c = 3 * (Control1 - Start);
        return (((((a * position) + b) * position) + c) * position) + Start;
    }

    // The derivative is zero at an end that is also a control point, so the direction to the next
    // point replaces it.
    public Vector2 FindTangent(float position)
    {
        if ((position == 0 && Start == Control1) || (position == 1 && Control2 == End))
        {
            var tangent = position == 0
                ? Control2 - Start
                : End - Control1;
            return tangent == Vector2.Zero
                ? End - Start
                : tangent;
        }

        return FindDerivative(position);
    }

    public Vector2 FindPoint(float position, out Vector2 direction)
    {
        direction = FindTangent(position);
        if (direction == Vector2.Zero)
        {
            direction = FindDirectionAtCusp(position);
        }

        return Evaluate(position);
    }

    public void Split(float position, out CubicCurve first, out CubicCurve second)
    {
        var a = Start + ((Control1 - Start) * position);
        var b = Control1 + ((Control2 - Control1) * position);
        var c = Control2 + ((End - Control2) * position);
        var left = a + ((b - a) * position);
        var right = b + ((c - b) * position);
        var middle = left + ((right - left) * position);
        first = new CubicCurve(Start, a, left, middle);
        second = new CubicCurve(middle, right, c, End);
    }

    // The positions where the curve starts to go back, in one or in both directions. The result is
    // their number.
    public int FindExtremes(Span<float> positions)
    {
        var a = End - Start + (3 * (Control1 - Control2));
        var b = 2 * (Start - Control1 - Control1 + Control2);
        var c = Control1 - Start;
        var count = PolynomialSolver.SolveQuadratic(a.X, b.X, c.X, positions);
        return count + PolynomialSolver.SolveQuadratic(a.Y, b.Y, c.Y, positions[count..]);
    }

    // The positions where the curve changes from a left turn to a right turn or the reverse. The
    // result is their number.
    public int FindInflections(Span<float> positions)
    {
        var a = Control1 - Start;
        var b = Control2 - (2 * Control1) + Start;
        var c = End + (3 * (Control1 - Control2)) - Start;
        return PolynomialSolver.SolveQuadratic(
            VectorMath.FindDeterminant(b, c),
            VectorMath.FindDeterminant(a, c),
            VectorMath.FindDeterminant(a, b),
            positions);
    }

    // The positions where the curve bends the most, up to three of them. The first and the second
    // derivative are at a right angle there.
    public int FindMaximumCurvatures(Span<float> positions)
    {
        var a = Control1 - Start;
        var b = Control2 - (2 * Control1) + Start;
        var c = End + (3 * (Control1 - Control2)) - Start;
        return PolynomialSolver.SolveCubic(
            (c.X * c.X) + (c.Y * c.Y),
            (3 * b.X * c.X) + (3 * b.Y * c.Y),
            (2 * b.X * b.X) + (c.X * a.X) + ((2 * b.Y * b.Y) + (c.Y * a.Y)),
            (a.X * b.X) + (a.Y * b.Y),
            positions);
    }

    // The position where the curve stops and goes on in the opposite direction, or null if it never
    // does.
    public float? FindCusp()
    {
        // The lines between the ends and their control points cross each other then.
        if (Start == Control1
            || Control2 == End
            || AreOnSameSide(Start, Control1, Control2, End)
            || AreOnSameSide(Control2, End, Start, Control1))
        {
            return null;
        }

        const int MaximumCount = 3;
        const float Precision = 1e-8f;
        Span<float> positions = stackalloc float[MaximumCount];
        var count = FindMaximumCurvatures(positions);
        var size = Vector2.DistanceSquared(Control1, Start) + Vector2.DistanceSquared(Control2, Control1) + Vector2.DistanceSquared(End, Control2);
        foreach (var position in positions[..count])
        {
            if (position is > 0 and < 1 && FindDerivative(position).LengthSquared() < size * Precision)
            {
                return position;
            }
        }

        return null;
    }

    // Whether two points are on the same side of the infinite line through two others.
    private static bool AreOnSameSide(Vector2 first, Vector2 second, Vector2 lineStart, Vector2 lineEnd)
    {
        var line = lineEnd - lineStart;
        return VectorMath.FindDeterminant(line, first - lineStart) * VectorMath.FindDeterminant(line, second - lineStart) >= 0;
    }

    // A third of the derivative. Only its direction and the comparison with the size of the curve
    // matter.
    private Vector2 FindDerivative(float position)
    {
        var a = End + (3 * (Control1 - Control2)) - Start;
        var b = 2 * (Control2 - (2 * Control1) + Start);
        var c = Control1 - Start;
        return (((a * position) + b) * position) + c;
    }

    private Vector2 FindDirectionAtCusp(float position)
    {
        Vector2 direction;
        var distance = End - Start;
        if (VectorMath.IsNearlyZero(position))
        {
            direction = Control2 - Start;
        }
        else if (VectorMath.IsNearlyZero(1 - position))
        {
            direction = End - Control1;
        }
        else
        {
            Split(position, out var first, out _);
            direction = first.End - first.Control2;
            if (direction == Vector2.Zero)
            {
                direction = first.End - first.Control1;
                distance = first.End - first.Start;
            }
        }

        return direction == Vector2.Zero
            ? distance
            : direction;
    }
}
