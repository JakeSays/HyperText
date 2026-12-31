// Copyright 2006 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace HyperText.Layout.Paths;

// A curve with one control point
internal readonly struct QuadraticCurve : IStrokedCurve
{
    public Vector2 Start { get; }

    public Vector2 Control { get; }

    public Vector2 End { get; }

    public QuadraticCurve(Vector2 start, Vector2 control, Vector2 end)
    {
        Start = start;
        Control = control;
        End = end;
    }

    public Vector2 Evaluate(float position)
    {
        var b = 2 * (Control - Start);
        var a = End - (2 * Control) + Start;
        return (((a * position) + b) * position) + Start;
    }

    // The derivative is zero at an end that is also the control point, so the direction of the
    // whole curve replaces it.
    public Vector2 FindTangent(float position)
    {
        if ((position == 0 && Start == Control) || (position == 1 && Control == End))
        {
            return End - Start;
        }

        var b = Control - Start;
        var a = End - Control - b;
        return 2 * ((a * position) + b);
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

    public void SplitInHalf(out QuadraticCurve first, out QuadraticCurve second)
    {
        const float Half = 0.5f;
        var left = Start + ((Control - Start) * Half);
        var right = Control + ((End - Control) * Half);
        var middle = left + ((right - left) * Half);
        first = new QuadraticCurve(Start, left, middle);
        second = new QuadraticCurve(middle, right, End);
    }

    // The position where the curve bends the most
    public float FindMaximumCurvature()
    {
        var a = Control - Start;
        var b = Start - Control - Control + End;
        var numerator = -((a.X * b.X) + (a.Y * b.Y));
        var denominator = (b.X * b.X) + (b.Y * b.Y);
        if (numerator <= 0)
        {
            return 0;
        }

        return numerator >= denominator
            ? 1
            : numerator / denominator;
    }

    // The positions where the curve starts to go back, in one or in both directions. The result is
    // their number.
    public int FindExtremes(Span<float> positions)
    {
        var a = Start - Control - Control + End;
        var b = Control - Start;
        var count = PolynomialSolver.SolveQuadratic(0, a.X, b.X, positions);
        return count + PolynomialSolver.SolveQuadratic(0, a.Y, b.Y, positions[count..]);
    }
}
