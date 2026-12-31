// Copyright 2008 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;

namespace HyperText.Layout.Paths;

// A curve that is parallel to a part of another curve. It is one of the two edges of a line.
internal sealed class StrokePiece
{
    private bool _hasStart;
    private bool _hasEnd;

    // The positions of the part on the original curve
    public float StartPosition { get; private set; }

    public float MiddlePosition { get; private set; }

    public float EndPosition { get; private set; }

    public Vector2 Start { get; private set; }

    public Vector2 Control { get; set; }

    public Vector2 End { get; private set; }

    public Vector2 StartTangent { get; private set; }

    public Vector2 EndTangent { get; private set; }

    // Whether the tangents have opposite directions and never meet.
    public bool HasOppositeTangents { get; set; }

    public QuadraticCurve Curve => new(Start, Control, End);

    // Chooses the part of the original curve. The result is false if it is too short for another
    // division.
    public bool Select(float start, float end)
    {
        const float Half = 0.5f;
        StartPosition = start;
        MiddlePosition = (start + end) * Half;
        EndPosition = end;
        _hasStart = false;
        _hasEnd = false;
        return StartPosition < MiddlePosition && MiddlePosition < EndPosition;
    }

    // Both pieces have one end in common, so it does not have to be calculated again.
    public bool SelectFirstHalf(StrokePiece parent)
    {
        if (!Select(parent.StartPosition, parent.MiddlePosition))
        {
            return false;
        }

        Start = parent.Start;
        StartTangent = parent.StartTangent;
        _hasStart = true;
        return true;
    }

    public bool SelectSecondHalf(StrokePiece parent)
    {
        if (!Select(parent.MiddlePosition, parent.EndPosition))
        {
            return false;
        }

        End = parent.End;
        EndTangent = parent.EndTangent;
        _hasEnd = true;
        return true;
    }

    // Finds both ends from the original curve. The distance is that between the two curves, and it
    // is negative on the right side.
    public void FindEnds<TCurve>(TCurve curve, float distance)
        where TCurve : struct, IStrokedCurve
    {
        if (!_hasStart)
        {
            Start = FindParallelPoint(curve, StartPosition, distance, out _, out var tangent);
            StartTangent = tangent;
            _hasStart = true;
        }

        if (!_hasEnd)
        {
            End = FindParallelPoint(curve, EndPosition, distance, out _, out var tangent);
            EndTangent = tangent;
            _hasEnd = true;
        }
    }

    // The point beside a point of a curve, at a right angle to the direction there.
    public static Vector2 FindParallelPoint<TCurve>(TCurve curve, float position, float distance, out Vector2 point, out Vector2 tangent)
        where TCurve : struct, IStrokedCurve
    {
        point = curve.FindPoint(position, out tangent);
        var length = float.Abs(distance);
        if (!VectorMath.ChangeLength(ref tangent, length))
        {
            tangent = new Vector2(length, 0);
        }

        return distance < 0
            ? point - VectorMath.TurnLeft(tangent)
            : point + VectorMath.TurnLeft(tangent);
    }
}
