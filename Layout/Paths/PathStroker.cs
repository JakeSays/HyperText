// Copyright 2008 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;

namespace HyperText.Layout.Paths;

// Calculates the area of a line along a path. It consists of the two edges of the line, the corners
// between the segments, and the ends.
internal sealed partial class PathStroker
{
    private readonly float _radius;
    private readonly float _inverseMiterLimit;
    private readonly LineCap _cap;

    // The left edge, and after the end of each part everything that belongs to it
    private readonly CurvePath _outer = new();

    // The right edge of the current part
    private readonly CurvePath _inner = new();

    // Circles around the points where a curve goes back
    private readonly CurvePath _cusps = new();
    private LineJoin _join;

    // The directions are at a right angle to the segments. The unit normals have the length 1, and
    // the others half of the width.
    private Vector2 _firstNormal;
    private Vector2 _firstUnitNormal;
    private Vector2 _previousNormal;
    private Vector2 _previousUnitNormal;
    private Vector2 _firstPoint;
    private Vector2 _previousPoint;
    private Vector2 _firstOuterPoint;

    // Where the current part starts in the list of points
    private int _firstOuterIndex;

    // The number of segments in the current part, or -1 if there is none
    private int _segmentCount = -1;
    private bool _isPreviousLine;
    private bool _hasSegmentWithDirection;

    private PathStroker(StrokeStyle style)
    {
        _radius = style.Width / 2;
        _cap = style.Cap;
        _join = style.Join;
        if (_join is LineJoin.Miter)
        {
            if (style.MiterLimit <= 1)
            {
                _join = LineJoin.Bevel;
            }
            else
            {
                _inverseMiterLimit = 1 / style.MiterLimit;
            }
        }
    }

    // The dashes of the style do not have an effect.
    public static CurvePath FindArea(CurvePath path, StrokeStyle style)
    {
        var stroker = new PathStroker(style);
        var isLine = false;
        var reader = new CurvePathReader(path, true);
        while (reader.MoveNext())
        {
            var segment = reader.Current;
            switch (segment.Command)
            {
                case CurveCommand.Move:
                    stroker.MoveTo(segment.End);
                    break;
                case CurveCommand.Line:
                    stroker.LineTo(segment.End, reader);
                    isLine = true;
                    break;
                case CurveCommand.Quadratic:
                    stroker.QuadraticTo(segment.Control1, segment.End);
                    isLine = false;
                    break;
                case CurveCommand.Conic:
                    stroker.ConicTo(segment.Control1, segment.End, segment.Weight);
                    isLine = false;
                    break;
                case CurveCommand.Cubic:
                    stroker.CubicTo(segment.Control1, segment.Control2, segment.End);
                    isLine = false;
                    break;
                case CurveCommand.Close when stroker.AddsPoint():
                    isLine = true;
                    break;
                case CurveCommand.Close:
                    stroker.Finish(true, isLine);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(path), segment.Command, "The command is not defined.");
            }
        }

        stroker.Finish(false, isLine);
        return stroker._outer;
    }

    // A closed part whose length is zero is only visible if the ends of the line are round or
    // longer than the line. The result is true in this case.
    private bool AddsPoint()
    {
        if (_cap is LineCap.Butt)
        {
            return false;
        }

        if (_segmentCount == 0)
        {
            LineTo(_firstPoint);
            return true;
        }

        return HaveSamePlace(_inner.Points, 0) && HaveSamePlace(_outer.Points, _firstOuterIndex);
    }

    private static bool HaveSamePlace(List<Vector2> points, int start)
    {
        for (var i = start + 1; i < points.Count; i++)
        {
            if (points[i] != points[start])
            {
                return false;
            }
        }

        return true;
    }

    private void MoveTo(Vector2 point)
    {
        if (_segmentCount > 0)
        {
            Finish(false, false);
        }

        _segmentCount = 0;
        _firstPoint = point;
        _previousPoint = point;
        _hasSegmentWithDirection = false;
    }

    // The reader is null if the segments after this one do not matter.
    private void LineTo(Vector2 point, CurvePathReader? following = null)
    {
        if (VectorMath.AreNearlyEqual(_previousPoint, point, VectorMath.Tolerance * Tolerance))
        {
            // Another segment has a direction for the ends of the line.
            if (_cap is LineCap.Butt || _hasSegmentWithDirection || (following is { } reader && LeadsSomewhere(reader)))
            {
                return;
            }
        }

        if (!StartSegment(point, true, out var normal, out var unitNormal))
        {
            return;
        }

        _outer.LineTo(point + normal);
        _inner.LineTo(point - normal);
        FinishSegment(point, normal, unitNormal);
    }

    // Whether one of the next segments in the same part has a direction.
    private static bool LeadsSomewhere(CurvePathReader reader)
    {
        while (reader.MoveNext())
        {
            var segment = reader.Current;
            if (segment.Command is CurveCommand.Move or CurveCommand.Close)
            {
                return false;
            }

            if (!segment.IsPoint)
            {
                return true;
            }
        }

        return false;
    }

    // The segment starts in the direction of the point. The result is false if the segment is not
    // visible.
    private bool StartSegment(Vector2 point, bool isLine, out Vector2 normal, out Vector2 unitNormal)
    {
        if (!FindNormal(point - _previousPoint, out normal, out unitNormal))
        {
            if (_cap is LineCap.Butt)
            {
                return false;
            }

            // The ends of a point are upright.
            normal = new Vector2(_radius, 0);
            unitNormal = new Vector2(1, 0);
        }

        if (_segmentCount == 0)
        {
            _firstNormal = normal;
            _firstUnitNormal = unitNormal;
            _firstOuterPoint = _previousPoint + normal;
            _outer.MoveTo(_firstOuterPoint);
            _inner.MoveTo(_previousPoint - normal);
        }
        else
        {
            AddJoin(unitNormal, isLine);
        }

        _isPreviousLine = isLine;
        return true;
    }

    private void FinishSegment(Vector2 point, Vector2 normal, Vector2 unitNormal)
    {
        _hasSegmentWithDirection = true;
        _previousPoint = point;
        _previousNormal = normal;
        _previousUnitNormal = unitNormal;
        _segmentCount++;
    }

    private bool FindNormal(Vector2 direction, out Vector2 normal, out Vector2 unitNormal)
    {
        unitNormal = direction;
        if (!VectorMath.ChangeLength(ref unitNormal, 1))
        {
            normal = default;
            return false;
        }

        unitNormal = VectorMath.TurnLeft(unitNormal);
        normal = unitNormal * _radius;
        return true;
    }

    // Ends the current part of the path.
    private void Finish(bool isClosed, bool isLine)
    {
        if (_segmentCount > 0)
        {
            if (isClosed)
            {
                AddJoin(_firstUnitNormal, isLine);
                _outer.Close();

                // The inner edge is a line of its own, in the opposite direction.
                _outer.MoveTo(_inner.LastPoint);
                _outer.AddReversed(_inner);
                _outer.Close();
            }
            else
            {
                AddCap(_previousPoint, _previousNormal, _inner.LastPoint, isLine);
                _outer.AddReversed(_inner);
                AddCap(_firstPoint, -_firstNormal, _firstOuterPoint, _isPreviousLine);
                _outer.Close();
            }

            if (!_cusps.IsEmpty)
            {
                _outer.Add(_cusps);
                _cusps.Clear();
            }
        }

        _inner.Clear();
        _segmentCount = -1;
        _firstOuterIndex = _outer.Points.Count;
    }
}
