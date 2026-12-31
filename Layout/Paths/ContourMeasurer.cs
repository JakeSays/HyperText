// Copyright 2018 Google LLC
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;

namespace HyperText.Layout.Paths;

// Measures the connected parts of a path. Curves are divided until their pieces are nearly
// straight.
internal sealed class ContourMeasurer
{
    // The number for the end of a segment. Whole numbers for the positions avoid rounding errors.
    private const int EndPosition = 0x3FFFFFFF;

    // How far the middle of a piece can be from a straight line.
    private const float Tolerance = 0.5f;
    private const int MaximumDepth = 8;

    private readonly List<ContourMeasure> _contours = [];
    private List<CurveSegment> _segments = [];
    private List<MeasuredPiece> _pieces = [];
    private float _distance;
    private Vector2 _start;
    private Vector2 _end;
    private bool _isClosed;

    private ContourMeasurer()
    {
    }

    // Parts whose length is zero are left out.
    public static List<ContourMeasure> Measure(CurvePath path)
    {
        var measurer = new ContourMeasurer();
        if (!path.IsFinite)
        {
            return [];
        }

        var reader = new CurvePathReader(path, false);
        while (reader.MoveNext())
        {
            measurer.Add(reader.Current);
        }

        measurer.Finish();
        return measurer._contours;
    }

    private void Add(CurveSegment segment)
    {
        switch (segment.Command)
        {
            case CurveCommand.Move:
                Finish();
                _start = segment.End;
                _end = segment.End;
                break;
            case CurveCommand.Line:
                Add(segment, AddLine(segment.Start, segment.End, _distance));
                break;
            case CurveCommand.Quadratic:
                Add(segment, AddQuadratic(segment.ToQuadratic(), _distance, 0, EndPosition, 0));
                break;
            case CurveCommand.Conic:
                Add(segment, AddConic(segment.ToConic(), _distance, 0, segment.Start, EndPosition, segment.End, 0));
                break;
            case CurveCommand.Cubic:
                Add(segment, AddCubic(segment.ToCubic(), _distance, 0, EndPosition, 0));
                break;
            case CurveCommand.Close:
                _isClosed = true;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(segment), segment.Command, "The command is not defined.");
        }
    }

    // A segment can be so short that it does not change the sum. The next one then starts at the
    // end of the one before.
    private void Add(CurveSegment segment, float distance)
    {
        if (distance > _distance)
        {
            _segments.Add(segment.WithStart(_end));
            _end = segment.End;
        }

        _distance = distance;
    }

    private void Finish()
    {
        if (_pieces.Count > 0 && float.IsFinite(_distance))
        {
            if (_isClosed)
            {
                Add(new CurveSegment(CurveCommand.Line, _end, _start), AddLine(_end, _start, _distance));
            }

            _contours.Add(new ContourMeasure(_segments, _pieces, _distance));
        }

        _segments = [];
        _pieces = [];
        _distance = 0;
        _isClosed = false;
    }

    private static float FindPosition(int number)
    {
        const float Factor = 1f / EndPosition;
        return number * Factor;
    }

    private static bool CanDivide(int start, int end, int depth)
    {
        const int SmallestSize = 1 << 10;
        return depth < MaximumDepth && end - start >= SmallestSize;
    }

    // Each method returns the distance from the start of the path to the end of its piece.
    private float AddPiece(Vector2 start, Vector2 end, float distance, int endNumber)
    {
        var result = distance + VectorMath.FindDistance(start, end);
        if (result > distance)
        {
            _pieces.Add(new MeasuredPiece(result, _segments.Count, FindPosition(endNumber)));
        }

        return result;
    }

    private float AddLine(Vector2 start, Vector2 end, float distance)
    {
        return AddPiece(start, end, distance, EndPosition);
    }

    private float AddQuadratic(QuadraticCurve curve, float distance, int start, int end, int depth)
    {
        // The distance between the middle of the curve and that of a straight line
        var bend = (curve.Control / 2) - ((curve.Start + curve.End) / 2 / 2);
        if (!CanDivide(start, end, depth) || !IsLarge(bend))
        {
            return AddPiece(curve.Start, curve.End, distance, end);
        }

        var middle = (start + end) / 2;
        curve.SplitInHalf(out var first, out var second);
        distance = AddQuadratic(first, distance, start, middle, depth + 1);
        return AddQuadratic(second, distance, middle, end, depth + 1);
    }

    private float AddConic(ConicCurve curve, float distance, int start, Vector2 startPoint, int end, Vector2 endPoint, int depth)
    {
        var middle = (start + end) / 2;
        var middlePoint = curve.Evaluate(FindPosition(middle));
        if (!VectorMath.IsFinite(middlePoint))
        {
            return distance;
        }

        if (!CanDivide(start, end, depth) || !IsLarge(middlePoint - ((startPoint + endPoint) * 0.5f)))
        {
            return AddPiece(startPoint, endPoint, distance, end);
        }

        distance = AddConic(curve, distance, start, startPoint, middle, middlePoint, depth + 1);
        return AddConic(curve, distance, middle, middlePoint, end, endPoint, depth + 1);
    }

    private float AddCubic(CubicCurve curve, float distance, int start, int end, int depth)
    {
        const float Third = 1f / 3;
        const float TwoThirds = 2f / 3;
        const float Half = 0.5f;
        var line = curve.End - curve.Start;
        var isStraight = !IsLarge(curve.Start + (line * Third) - curve.Control1) && !IsLarge(curve.Start + (line * TwoThirds) - curve.Control2);
        if (!CanDivide(start, end, depth) || isStraight)
        {
            return AddPiece(curve.Start, curve.End, distance, end);
        }

        var middle = (start + end) / 2;
        curve.Split(Half, out var first, out var second);
        distance = AddCubic(first, distance, start, middle, depth + 1);
        return AddCubic(second, distance, middle, end, depth + 1);
    }

    private static bool IsLarge(Vector2 distance)
    {
        return MathF.Max(MathF.Abs(distance.X), MathF.Abs(distance.Y)) > Tolerance;
    }
}
