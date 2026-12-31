// Copyright 2006 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace HyperText.Layout.Paths;

internal sealed partial class PathStroker
{
    // Draws the end of a line around the pivot. The normal leads to the edge where the outline is
    // at the moment, and the outline continues at the target.
    private void AddCap(Vector2 pivot, Vector2 normal, Vector2 target, bool isLine)
    {
        var direction = VectorMath.TurnRight(normal);
        switch (_cap)
        {
            case LineCap.Butt:
                _outer.LineTo(target);
                break;
            case LineCap.Round:
                var tip = pivot + direction;
                _outer.ConicTo(tip + normal, tip, ConicCurve.QuarterWeight);
                _outer.ConicTo(tip - normal, target, ConicCurve.QuarterWeight);
                break;
            case LineCap.Square when isLine:
                _outer.LastPoint = pivot + normal + direction;
                _outer.LineTo(pivot - normal + direction);
                break;
            case LineCap.Square:
                _outer.LineTo(pivot + normal + direction);
                _outer.LineTo(pivot - normal + direction);
                _outer.LineTo(target);
                break;
            default:
                throw new InvalidOperationException($"The end {_cap} of a line is not defined.");
        }
    }

    // Connects the previous segment with the next one, which has the given direction.
    private void AddJoin(Vector2 unitNormal, bool isLine)
    {
        switch (_join)
        {
            case LineJoin.Miter:
                AddSharpJoin(unitNormal, isLine);
                break;
            case LineJoin.Round:
                AddRoundJoin(unitNormal);
                break;
            case LineJoin.Bevel:
                AddJoin(unitNormal, null, false);
                break;
            default:
                throw new InvalidOperationException($"The corner {_join} of a line is not defined.");
        }
    }

    private void AddRoundJoin(Vector2 unitNormal)
    {
        if (VectorMath.IsNearlyZero(1 - Vector2.Dot(_previousUnitNormal, unitNormal)))
        {
            return;
        }

        FindSides(unitNormal, out var outside, out var inside, out var sign);
        var curves = ConicCurve.CreateArc(sign * _previousUnitNormal, sign * unitNormal, sign > 0, _previousPoint, _radius);
        if (curves.Count == 0)
        {
            return;
        }

        foreach (var curve in curves)
        {
            outside.ConicTo(curve.Control, curve.End, curve.Weight);
        }

        AddInsideOfJoin(inside, sign * unitNormal * _radius);
    }

    // The corner is cut off if it would be too long.
    private void AddSharpJoin(Vector2 unitNormal, bool isLine)
    {
        var cosine = Vector2.Dot(_previousUnitNormal, unitNormal);
        if (cosine >= 0 && VectorMath.IsNearlyZero(1 - cosine))
        {
            return;
        }

        if (cosine < 0 && VectorMath.IsNearlyZero(1 + cosine))
        {
            // The line goes back. Skia does not look which side is outside then.
            var normal = unitNormal * _radius;
            _outer.LineTo(_previousPoint + normal);
            AddInsideOfJoin(_inner, normal);
            return;
        }

        var sign = FindSign(unitNormal);
        var before = sign * _previousUnitNormal;
        var after = sign * unitNormal;
        if (cosine == 0 && _inverseMiterLimit <= ConicCurve.QuarterWeight)
        {
            AddJoin(unitNormal, (before + after) * _radius, isLine);
            return;
        }

        var sine = MathF.Sqrt((1 + cosine) / 2);
        if (sine < _inverseMiterLimit)
        {
            AddJoin(unitNormal, null, false);
            return;
        }

        // The sum of two nearly opposite vectors is not exact.
        var tip = cosine >= 0
            ? before + after
            : sign * new Vector2(after.Y - before.Y, before.X - after.X);
        VectorMath.ChangeLength(ref tip, _radius / sine);
        AddJoin(unitNormal, tip, isLine);
    }

    // The tip relates to the point between the segments, and is null if the corner is cut off. If a
    // line follows, it continues from the tip.
    private void AddJoin(Vector2 unitNormal, Vector2? tip, bool isLine)
    {
        FindSides(unitNormal, out var outside, out var inside, out var sign);
        var normal = sign * unitNormal * _radius;
        if (tip is { } distance)
        {
            if (_isPreviousLine)
            {
                outside.LastPoint = _previousPoint + distance;
            }
            else
            {
                outside.LineTo(_previousPoint + distance);
            }
        }

        if (!isLine)
        {
            outside.LineTo(_previousPoint + normal);
        }

        AddInsideOfJoin(inside, normal);
    }

    // The way through the middle avoids holes in the area if the segments are shorter than the
    // width of the line.
    private void AddInsideOfJoin(CurvePath inside, Vector2 normal)
    {
        inside.LineTo(_previousPoint);
        inside.LineTo(_previousPoint - normal);
    }

    // The outside of the corner is on the left if the path turns to the right.
    private void FindSides(Vector2 unitNormal, out CurvePath outside, out CurvePath inside, out int sign)
    {
        sign = FindSign(unitNormal);
        outside = sign > 0
            ? _outer
            : _inner;
        inside = sign > 0
            ? _inner
            : _outer;
    }

    private int FindSign(Vector2 unitNormal)
    {
        return _previousUnitNormal.X * unitNormal.Y > _previousUnitNormal.Y * unitNormal.X
            ? 1
            : -1;
    }
}
