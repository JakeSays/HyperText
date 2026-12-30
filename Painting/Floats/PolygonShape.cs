// Copyright (C) 2012 Adobe Systems Incorporated. All rights reserved.
//
// Redistribution and use in source and binary forms, with or without
// modification, are permitted provided that the following conditions
// are met:
//
// 1. Redistributions of source code must retain the above
//    copyright notice, this list of conditions and the following
//    disclaimer.
// 2. Redistributions in binary form must reproduce the above
//    copyright notice, this list of conditions and the following
//    disclaimer in the documentation and/or other materials
//    provided with the distribution.
//
// THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
// "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
// LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS
// FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE
// COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT,
// INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES
// (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
// SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION)
// HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT,
// STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
// ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED
// OF THE POSSIBILITY OF SUCH DAMAGE.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Floats;

// The shape of "polygon()" with sharp corners
internal sealed class PolygonShape : FloatShape
{
    private const int MinimumEdgeCount = 3;

    // Empty if the polygon does not have an area
    private readonly List<Edge> _edges;
    private readonly PaintRect _bounds;
    private readonly float _margin;

    protected override LogicalRect Bounds
    {
        get
        {
            var bounds = _bounds.Expand(_margin);
            return new LogicalRect(
                new LogicalOffset(LayoutUnit.FromPixels(bounds.Left), LayoutUnit.FromPixels(bounds.Top)),
                new LogicalSize(LayoutUnit.FromPixels(bounds.Width), LayoutUnit.FromPixels(bounds.Height)));
        }
    }

    public PolygonShape(Vector2[] points, float margin)
    {
        _margin = margin;
        _edges = FindEdges(points);
        if (points.Length == 0)
        {
            return;
        }

        var smallest = points[0];
        var largest = points[0];
        foreach (var edge in _edges)
        {
            smallest = Vector2.Min(smallest, edge.Start);
            largest = Vector2.Max(largest, edge.Start);
        }

        _bounds = new PaintRect(smallest.X, smallest.Y, largest.X, largest.Y);
    }

    public override ShapeInterval? FindInterval(LayoutUnit lineOffset, LayoutUnit lineHeight)
    {
        var start = lineOffset.ToSingle();
        var end = start + lineHeight.ToSingle();
        if (_bounds.IsEmpty || end + _margin < _bounds.Top || start - _margin > _bounds.Bottom)
        {
            return null;
        }

        var result = new Range(float.PositiveInfinity, float.NegativeInfinity);
        foreach (var edge in _edges)
        {
            if (edge.Top == edge.Bottom || edge.Top > end + _margin || edge.Bottom < start - _margin)
            {
                continue;
            }

            if (_margin == 0)
            {
                result = result.Unite(edge.FindRange(start, end));
                continue;
            }

            // Everything within the distance of the edge: the edge moved to both sides, and a circle around each end
            var distance = edge.FindNormal() * _margin;
            result = result.Unite(edge.Move(-distance).FindRange(start, end))
                .Unite(edge.Move(distance).FindRange(start, end))
                .Unite(FindCircleRange(edge.Start, start, end))
                .Unite(FindCircleRange(edge.End, start, end));
        }

        return result.Right > result.Left
            ? new ShapeInterval(result.Left, result.Right)
            : null;
    }

    // Several points on the same line belong to a single edge.
    private static List<Edge> FindEdges(Vector2[] points)
    {
        var edges = new List<Edge>();
        if (points.Length < MinimumEdgeCount)
        {
            return edges;
        }

        var step = IsClockwise(points)
            ? 1
            : points.Length - 1;
        var index = 0;
        do
        {
            var next = FindNextCorner(points, index, step);
            edges.Add(new Edge(points[index], points[next]));
            index = next;
        }
        while (index != 0);

        const int MinimumMergeCount = 4;
        if (edges.Count >= MinimumMergeCount && AreOnLine(edges[^1].Start, edges[^1].End, edges[0].End))
        {
            edges[0] = new Edge(edges[^1].Start, edges[0].End);
            edges.RemoveAt(edges.Count - 1);
        }

        if (edges.Count < MinimumEdgeCount)
        {
            edges.Clear();
        }

        return edges;
    }

    private static bool IsClockwise(Vector2[] points)
    {
        var highest = 0;
        for (var i = 1; i < points.Length; i++)
        {
            if (points[i].Y < points[highest].Y || (points[i].Y == points[highest].Y && points[i].X < points[highest].X))
            {
                highest = i;
            }
        }

        var next = points[(highest + 1) % points.Length];
        var previous = points[(highest + points.Length - 1) % points.Length];
        return FindCrossProduct(points[highest] - previous, next - previous) > 0;
    }

    private static int FindNextCorner(Vector2[] points, int index, int step)
    {
        var next = (index + step) % points.Length;
        while (next != 0 && points[next] == points[index])
        {
            next = (next + step) % points.Length;
        }

        while (next != 0)
        {
            var following = (next + step) % points.Length;
            if (!AreOnLine(points[index], points[next], points[following]))
            {
                break;
            }

            next = following;
        }

        return next;
    }

    private static bool AreOnLine(Vector2 first, Vector2 second, Vector2 third)
    {
        return FindCrossProduct(second - first, third - first) == 0;
    }

    private static float FindCrossProduct(Vector2 first, Vector2 second)
    {
        return (first.X * second.Y) - (first.Y * second.X);
    }

    private Range? FindCircleRange(Vector2 center, float start, float end)
    {
        if (start >= center.Y + _margin || end <= center.Y - _margin)
        {
            return null;
        }

        if (center.Y >= start && center.Y <= end)
        {
            return new Range(center.X - _margin, center.X + _margin);
        }

        var closestEdge = end < center.Y
            ? end
            : start;
        var edge = closestEdge - center.Y;
        var distance = _margin * MathF.Sqrt(1 - (edge * edge / (_margin * _margin)));
        return new Range(center.X - distance, center.X + distance);
    }

    private readonly struct Range
    {
        public float Left { get; }

        public float Right { get; }

        public Range(float left, float right)
        {
            Left = left;
            Right = right;
        }

        public Range Unite(Range? other)
        {
            return other is { } range
                ? new Range(float.Min(Left, range.Left), float.Max(Right, range.Right))
                : this;
        }
    }

    private readonly struct Edge
    {
        public Vector2 Start { get; }

        public Vector2 End { get; }

        public float Top => float.Min(Start.Y, End.Y);

        public float Bottom => float.Max(Start.Y, End.Y);

        private float Left => float.Min(Start.X, End.X);

        private float Right => float.Max(Start.X, End.X);

        public Edge(Vector2 start, Vector2 end)
        {
            Start = start;
            End = end;
        }

        public Edge Move(Vector2 distance)
        {
            return new Edge(Start + distance, End + distance);
        }

        // The direction to the inside of the polygon
        public Vector2 FindNormal()
        {
            var direction = End - Start;
            if (direction.X == 0)
            {
                return direction.Y > 0
                    ? -Vector2.UnitX
                    : Vector2.UnitX;
            }

            if (direction.Y == 0)
            {
                return direction.X > 0
                    ? Vector2.UnitY
                    : -Vector2.UnitY;
            }

            var length = direction.Length();
            return new Vector2(-direction.Y / length, direction.X / length);
        }

        // The part of the edge beside a line, or null if there is none
        public Range? FindRange(float start, float end)
        {
            var isOutside = end < Top || start > Bottom;
            if (isOutside || start == Bottom || end == Top)
            {
                return null;
            }

            if (start <= Top && end >= Bottom)
            {
                return new Range(Left, Right);
            }

            var upper = Start.Y < End.Y
                ? Start
                : End;
            var lower = Start.Y < End.Y
                ? End
                : Start;
            var first = upper.Y < start
                ? FindPosition(start)
                : upper.X;
            var second = lower.Y > end
                ? FindPosition(end)
                : lower.X;
            return new Range(float.Min(first, second), float.Max(first, second));
        }

        private float FindPosition(float height)
        {
            return Start.Y == End.Y || Start.X == End.X
                ? Left
                : Start.X + ((height - Start.Y) * (End.X - Start.X) / (End.Y - Start.Y));
        }
    }
}
