// Copyright 2008 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace HyperText.Layout.Paths;

internal sealed partial class PathStroker
{
    // How far the calculated edge can be from the exact one.
    private const float Tolerance = 0.25f;
    private const float SquaredTolerance = Tolerance * Tolerance;

    // Whether the tangents of the current piece of a cubic curve meet each other, so that a simpler
    // curve can replace it.
    private bool _hasMeetingTangents;
    private int _depth;

    private void QuadraticTo(Vector2 control, Vector2 end)
    {
        var curve = new QuadraticCurve(_previousPoint, control, end);
        if (!IsVector(control - _previousPoint) || !IsVector(end - control))
        {
            LineTo(end);
            return;
        }

        if (AreOnLine([curve.Start, curve.Control, curve.End]))
        {
            var position = curve.FindMaximumCurvature();
            if (position is 0 or 1)
            {
                LineTo(end);
            }
            else
            {
                AddLinesWithRoundJoins([curve.Evaluate(position), end]);
            }

            return;
        }

        AddCurve(curve, control, end, end - control);
    }

    private void ConicTo(Vector2 control, Vector2 end, float weight)
    {
        var curve = new ConicCurve(_previousPoint, control, end, weight);
        if (!IsVector(control - _previousPoint) || !IsVector(end - control))
        {
            LineTo(end);
            return;
        }

        if (AreOnLine([curve.Start, curve.Control, curve.End]))
        {
            // The place for the usual weight is close enough.
            var position = new QuadraticCurve(curve.Start, curve.Control, curve.End).FindMaximumCurvature();
            if (position == 0 || float.IsNaN(position))
            {
                LineTo(end);
            }
            else
            {
                AddLinesWithRoundJoins([curve.Evaluate(position), end]);
            }

            return;
        }

        AddCurve(curve, control, end, end - control);
    }

    private void CubicTo(Vector2 control1, Vector2 control2, Vector2 end)
    {
        var curve = new CubicCurve(_previousPoint, control1, control2, end);
        var hasFirst = IsVector(control1 - _previousPoint);
        var hasSecond = IsVector(control2 - control1);
        var hasThird = IsVector(end - control2);
        if (!(hasFirst && hasSecond) && !(hasFirst && hasThird) && !(hasSecond && hasThird))
        {
            LineTo(end);
            return;
        }

        if (AreOnLine([curve.Start, curve.Control1, curve.Control2, curve.End]))
        {
            AddStraightCubic(curve);
            return;
        }

        var target = hasFirst
            ? control1
            : control2;
        if (!StartSegment(target, false, out var normal, out var unitNormal))
        {
            LineTo(end);
            return;
        }

        const int MaximumInflectionCount = 2;
        Span<float> inflections = stackalloc float[MaximumInflectionCount];
        var count = curve.FindInflections(inflections);
        var start = 0f;
        for (var i = 0; i <= count; i++)
        {
            var next = i < count
                ? inflections[i]
                : 1;
            AddEdges(curve, start, next);
            start = next;
        }

        if (curve.FindCusp() is { } cusp)
        {
            _cusps.AddCircle(curve.Evaluate(cusp), _radius);
        }

        FindEndNormal(FindEndDirection(curve), ref normal, ref unitNormal);
        FinishSegment(end, normal, unitNormal);
    }

    // The direction at the end of a cubic curve, or zero if the one at its start replaces it
    private static Vector2 FindEndDirection(CubicCurve curve)
    {
        var hasStart = IsVector(curve.Control1 - curve.Start) || IsVector(curve.Control2 - curve.Start);
        if (!hasStart)
        {
            return Vector2.Zero;
        }

        return IsVector(curve.End - curve.Control2)
            ? curve.End - curve.Control2
            : curve.End - curve.Control1;
    }

    // The curve goes back and forth on a straight line.
    private void AddStraightCubic(CubicCurve curve)
    {
        const int MaximumCount = 3;
        Span<float> positions = stackalloc float[MaximumCount];
        Span<Vector2> points = stackalloc Vector2[MaximumCount + 1];
        var count = 0;
        foreach (var position in positions[..curve.FindMaximumCurvatures(positions)])
        {
            if (position is <= 0 or >= 1)
            {
                continue;
            }

            points[count] = curve.Evaluate(position);
            if (points[count] != curve.Start && points[count] != curve.End)
            {
                count++;
            }
        }

        points[count] = curve.End;
        AddLinesWithRoundJoins(points[..(count + 1)]);
    }

    private void AddLinesWithRoundJoins(ReadOnlySpan<Vector2> points)
    {
        LineTo(points[0]);
        var join = _join;
        _join = LineJoin.Round;
        foreach (var point in points[1..])
        {
            LineTo(point);
        }

        _join = join;
    }

    private void AddCurve<TCurve>(TCurve curve, Vector2 control, Vector2 end, Vector2 endDirection)
        where TCurve : struct, IStrokedCurve
    {
        if (!StartSegment(control, false, out var normal, out var unitNormal))
        {
            LineTo(end);
            return;
        }

        AddEdges(curve, 0, 1);
        FindEndNormal(endDirection, ref normal, ref unitNormal);
        FinishSegment(end, normal, unitNormal);
    }

    // The normal at the start remains if the end does not have a direction.
    private void FindEndNormal(Vector2 direction, ref Vector2 normal, ref Vector2 unitNormal)
    {
        if (FindNormal(direction, out var endNormal, out var endUnitNormal))
        {
            normal = endNormal;
            unitNormal = endUnitNormal;
        }
    }

    private void AddEdges<TCurve>(TCurve curve, float start, float end)
        where TCurve : struct, IStrokedCurve
    {
        foreach (var distance in (ReadOnlySpan<float>)[_radius, -_radius])
        {
            _depth = 0;
            _hasMeetingTangents = typeof(TCurve) != typeof(CubicCurve);
            var piece = new StrokePiece();
            piece.Select(start, end);
            AddPiece(curve, piece, distance);
        }
    }

    // Adds curves to an edge until they are close enough to the exact one. The result is false if
    // the numbers are too large.
    private bool AddPiece<TCurve>(TCurve curve, StrokePiece piece, float distance)
        where TCurve : struct, IStrokedCurve
    {
        var isCubic = typeof(TCurve) == typeof(CubicCurve);
        var edge = distance > 0
            ? _outer
            : _inner;
        if (!_hasMeetingTangents)
        {
            piece.FindEnds(curve, distance);
            var result = IntersectTangents(piece, false);
            if (result is PieceResult.Curve)
            {
                _hasMeetingTangents = true;
            }
            else if ((result is PieceResult.Straight || AreClose(piece.Start, piece.End, Tolerance)) && IsMiddleOnLine(curve, piece, distance))
            {
                edge.LineTo(piece.End);
                return true;
            }
        }

        if (_hasMeetingTangents)
        {
            switch (FindPiece(curve, piece, distance))
            {
                case PieceResult.Curve:
                    edge.QuadraticTo(piece.Control, piece.End);
                    return true;
                case PieceResult.Straight when !isCubic || !piece.HasOppositeTangents:
                    edge.LineTo(piece.End);
                    return true;
                case PieceResult.Straight:
                case PieceResult.Split:
                    break;
                default:
                    throw new InvalidOperationException("The result is not defined.");
            }
        }

        if (!VectorMath.IsFinite(piece.End))
        {
            return false;
        }

        _depth++;
        var half = new StrokePiece();
        if (_depth > FindMaximumDepth(isCubic) || !half.SelectFirstHalf(piece))
        {
            edge.LineTo(piece.End);
            _depth--;
            return true;
        }

        if (!AddPiece(curve, half, distance))
        {
            return false;
        }

        if (!half.SelectSecondHalf(piece))
        {
            edge.LineTo(piece.End);
            _depth--;
            return true;
        }

        if (!AddPiece(curve, half, distance))
        {
            return false;
        }

        _depth--;
        return true;
    }

    // These limits are large enough for all usual curves.
    private int FindMaximumDepth(bool isCubic)
    {
        const int UsualDepth = 16;
        const int CubicDepth = 24;
        const int TangentDepth = 15;
        if (!isCubic)
        {
            return UsualDepth;
        }

        return _hasMeetingTangents
            ? CubicDepth
            : TangentDepth;
    }

    private static bool IsMiddleOnLine<TCurve>(TCurve curve, StrokePiece piece, float distance)
        where TCurve : struct, IStrokedCurve
    {
        var middle = StrokePiece.FindParallelPoint(curve, piece.MiddlePosition, distance, out _, out _);
        return FindDistanceToLine(middle, piece.Start, piece.End) < SquaredTolerance;
    }

    // Finds a curve between both ends of a piece that has the same tangents there, and compares it
    // with the exact edge.
    private static PieceResult FindPiece<TCurve>(TCurve curve, StrokePiece piece, float distance)
        where TCurve : struct, IStrokedCurve
    {
        piece.FindEnds(curve, distance);
        var result = IntersectTangents(piece, true);
        if (result is not PieceResult.Curve)
        {
            return result;
        }

        var middle = StrokePiece.FindParallelPoint(curve, piece.MiddlePosition, distance, out var center, out _);
        return Compare(piece.Curve, middle, center);
    }

    // Finds the point where the tangents of both ends meet. This is the control point of the curve
    // between them.
    private static PieceResult IntersectTangents(StrokePiece piece, bool needsControl)
    {
        var start = piece.StartTangent;
        var end = piece.EndTangent;
        var denominator = VectorMath.FindDeterminant(start, end);
        if (denominator == 0 || !float.IsFinite(denominator))
        {
            piece.HasOppositeTangents = Vector2.Dot(start, end) < 0;
            return PieceResult.Straight;
        }

        piece.HasOppositeTangents = false;
        var distance = piece.Start - piece.End;
        var startNumerator = VectorMath.FindDeterminant(end, distance);
        var endNumerator = VectorMath.FindDeterminant(start, distance);
        if ((startNumerator >= 0) == (endNumerator >= 0))
        {
            // The control point would be outside of the ends.
            var startDistance = FindDistanceToTangent(piece.Start, piece.End, end);
            var endDistance = FindDistanceToTangent(piece.End, piece.Start, start);
            return MathF.Max(startDistance, endDistance) <= SquaredTolerance
                ? PieceResult.Straight
                : PieceResult.Split;
        }

        // The tangents are nearly parallel if the quotient is so large that adding one does not
        // change it.
        var position = startNumerator / denominator;
        if (position > position - 1)
        {
            if (needsControl)
            {
                piece.Control = piece.Start + (start * position);
            }

            return PieceResult.Curve;
        }

        piece.HasOppositeTangents = Vector2.Dot(start, end) < 0;
        return PieceResult.Straight;
    }

    // Compares the middle of the exact edge with a curve. The center is the point of the original
    // curve at the same position.
    private static PieceResult Compare(QuadraticCurve curve, Vector2 middle, Vector2 center)
    {
        const float Half = 0.5f;
        var isClose = AreClose(middle, curve.Evaluate(Half), Tolerance);
        if (!isClose)
        {
            if (!IsNearBounds(curve, middle))
            {
                return PieceResult.Split;
            }

            // The line from the center through the middle has to cross the curve close to the
            // middle.
            const int MaximumCount = 2;
            Span<float> positions = stackalloc float[MaximumCount];
            var line = center - middle;
            var a = VectorMath.FindDeterminant(line, curve.End - middle);
            var b = VectorMath.FindDeterminant(line, curve.Control - middle);
            var c = VectorMath.FindDeterminant(line, curve.Start - middle);
            a += c - (2 * b);
            b -= c;
            if (PolynomialSolver.SolveQuadratic(a, 2 * b, c, positions) != 1)
            {
                return PieceResult.Split;
            }

            var tolerance = Tolerance * (1 - (MathF.Abs(positions[0] - Half) * 2));
            if (!AreClose(middle, curve.Evaluate(positions[0]), tolerance))
            {
                return PieceResult.Split;
            }
        }

        return HasSharpAngle(curve)
            ? PieceResult.Split
            : PieceResult.Curve;
    }

    private static bool IsNearBounds(QuadraticCurve curve, Vector2 point)
    {
        var minimum = Vector2.Min(Vector2.Min(curve.Start, curve.Control), curve.End);
        var maximum = Vector2.Max(Vector2.Max(curve.Start, curve.Control), curve.End);
        return point.X + Tolerance >= minimum.X
            && point.X - Tolerance <= maximum.X
            && point.Y + Tolerance >= minimum.Y
            && point.Y - Tolerance <= maximum.Y;
    }

    private static bool HasSharpAngle(QuadraticCurve curve)
    {
        var smaller = curve.Control - curve.Start;
        var larger = curve.Control - curve.End;
        var smallerLength = smaller.LengthSquared();
        var largerLength = larger.LengthSquared();
        if (smallerLength > largerLength)
        {
            (smaller, larger) = (larger, smaller);
            largerLength = smallerLength;
        }

        return VectorMath.ChangeLength(ref smaller, largerLength) && Vector2.Dot(smaller, larger) > 0;
    }

    private static bool AreClose(Vector2 first, Vector2 second, float distance)
    {
        return Vector2.DistanceSquared(first, second) <= distance * distance;
    }

    // Whether the vector is long enough for a direction.
    private static bool IsVector(Vector2 vector)
    {
        return VectorMath.IsFinite(vector) && vector != Vector2.Zero;
    }

    // Whether all points are close to the line between the two that are the farthest away from each
    // other.
    private static bool AreOnLine(ReadOnlySpan<Vector2> points)
    {
        const float QuadraticFactor = 0.000005f;
        const float CubicFactor = 0.00001f;
        var largest = -1f;
        var first = 0;
        var last = 0;
        for (var i = 0; i < points.Length; i++)
        {
            for (var k = i + 1; k < points.Length; k++)
            {
                var difference = Vector2.Abs(points[k] - points[i]);
                var distance = MathF.Max(difference.X, difference.Y);
                if (largest < distance)
                {
                    largest = distance;
                    first = i;
                    last = k;
                }
            }
        }

        const int QuadraticPointCount = 3;
        var factor = points.Length == QuadraticPointCount
            ? QuadraticFactor
            : CubicFactor;
        var tolerance = largest * largest * factor;
        for (var i = 0; i < points.Length; i++)
        {
            if (i != first && i != last && !(FindDistanceToLine(points[i], points[first], points[last]) <= tolerance))
            {
                return false;
            }
        }

        return true;
    }

    // The distance between a point and a line, if the closest point is on the line. Otherwise, it
    // is the distance to the start, as in Skia.
    private static float FindDistanceToLine(Vector2 point, Vector2 start, Vector2 end)
    {
        var position = FindClosestPosition(point, start, end - start);
        return position is >= 0 and <= 1
            ? Vector2.DistanceSquared((start * (1 - position)) + (end * position), point)
            : Vector2.DistanceSquared(point, start);
    }

    // The same for a tangent. This formula has another rounding error, and the results have to be
    // those of Skia.
    private static float FindDistanceToTangent(Vector2 point, Vector2 start, Vector2 tangent)
    {
        var position = FindClosestPosition(point, start, tangent);
        return position is >= 0 and <= 1
            ? Vector2.DistanceSquared(start + (tangent * position), point)
            : Vector2.DistanceSquared(point, start);
    }

    private static float FindClosestPosition(Vector2 point, Vector2 start, Vector2 line)
    {
        return Vector2.Dot(line, point - start) / Vector2.Dot(line, line);
    }
}
