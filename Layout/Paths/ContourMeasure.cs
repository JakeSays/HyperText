// Copyright 2018 Google LLC
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;

namespace HyperText.Layout.Paths;

// The length of a connected part of a path, and the places on it
internal sealed class ContourMeasure
{
    private readonly List<CurveSegment> _segments;
    private readonly List<MeasuredPiece> _pieces;

    public float Length { get; }

    public ContourMeasure(List<CurveSegment> segments, List<MeasuredPiece> pieces, float length)
    {
        _segments = segments;
        _pieces = pieces;
        Length = length;
    }

    // The place at a distance from the start, and the direction there as a vector with the length
    // one. Distances outside of the part lead to its ends. The result is null if the distance is
    // not a number.
    public Vector2? FindPoint(float distance, out Vector2 direction)
    {
        direction = default;
        if (float.IsNaN(distance))
        {
            return null;
        }

        var segment = FindSegment(Math.Clamp(distance, 0, Length), out var position);
        if (float.IsNaN(position))
        {
            return null;
        }

        switch (segment.Command)
        {
            case CurveCommand.Line:
                direction = VectorMath.Normalize(segment.End - segment.Start);
                return segment.Start + ((segment.End - segment.Start) * position);
            case CurveCommand.Quadratic:
                var quadratic = segment.ToQuadratic();
                direction = VectorMath.Normalize(quadratic.FindTangent(position));
                return quadratic.Evaluate(position);
            case CurveCommand.Conic:
                var conic = segment.ToConic();
                direction = VectorMath.Normalize(conic.FindTangent(position));
                return conic.Evaluate(position);
            case CurveCommand.Cubic:
                var cubic = segment.ToCubic();
                direction = VectorMath.Normalize(cubic.FindTangent(position));
                return cubic.Evaluate(position);
            case CurveCommand.Move:
            case CurveCommand.Close:
            default:
                throw new InvalidOperationException($"The command {segment.Command} does not have a length.");
        }
    }

    private CurveSegment FindSegment(float distance, out float position)
    {
        var low = 0;
        var high = _pieces.Count - 1;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_pieces[middle].Distance < distance)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        // The piece before this one can belong to the same segment.
        var piece = _pieces[high];
        var startDistance = 0f;
        var startPosition = 0f;
        if (high > 0)
        {
            var previous = _pieces[high - 1];
            startDistance = previous.Distance;
            startPosition = previous.Segment == piece.Segment
                ? previous.Position
                : 0;
        }

        position = startPosition + ((piece.Position - startPosition) * (distance - startDistance) / (piece.Distance - startDistance));
        return _segments[piece.Segment];
    }
}
