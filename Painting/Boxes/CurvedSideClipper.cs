// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;

namespace HyperText.Painting.Boxes;

// Limits the drawing to one side of a border whose corners are flat or curve to the inside. Such
// corners can come close to the opposite side. At first, everything outside of the side and its two
// corners disappears, and then the half of each corner that belongs to the neighbor.
internal sealed class CurvedSideClipper
{
    private readonly DisplayListBuilder _list;
    private readonly ImmutableArray<Corner> _corners;
    private readonly PaintRect _outer;
    private readonly PaintRect _inner;

    public CurvedSideClipper(DisplayListBuilder list, RoundedRect outer, RoundedRect inner, CornerCurves curves)
    {
        _list = list;
        _outer = outer.Rect;
        _inner = inner.Rect;
        var outerCorners = BoxCorner.CreateAll(outer.Rect, outer.Radii, outer.Curves);
        var innerCorners = BoxCorner.CreateAll(inner.Rect, inner.Radii, inner.Curves);
        var originCorners = BoxCorner.CreateAll(curves.OriginRect, curves.OriginRadii, curves);
        var corners = ImmutableArray.CreateBuilder<Corner>(outerCorners.Length);
        for (var i = 0; i < outerCorners.Length; i++)
        {
            corners.Add(new Corner(Align(outerCorners[i], i, outer.Rect), Align(innerCorners[i], i, inner.Rect), innerCorners[i].Outer));
        }

        _corners = corners.MoveToImmutable();

        BoxCorner Align(BoxCorner corner, int index, PaintRect rect)
        {
            var origin = curves.OriginRect;
            float[] distances = [rect.Left - origin.Left, rect.Top - origin.Top, origin.Right - rect.Right, origin.Bottom - rect.Bottom];
            return corner.AlignTo(originCorners[index], distances[index], distances[(index + 1) % distances.Length]);
        }
    }

    // The first corner is that at the top or at the left. The corners only have to be cut if the
    // neighbors look different.
    public void Clip(BoxSide side, bool isFirstSoft, bool isSecondSoft, bool needsCuts)
    {
        // The corners follow each other clockwise, starting with the first one of this side.
        var index = (int)side;
        var first = _corners[index];
        var second = _corners[(index + 1) % 4];
        var third = _corners[(index + 2) % 4];
        var fourth = _corners[(index + 3) % 4];
        var width = side switch
        {
            BoxSide.Top => new Vector2(0, _inner.Top - _outer.Top),
            BoxSide.Right => new Vector2(_inner.Right - _outer.Right, 0),
            BoxSide.Bottom => new Vector2(0, _inner.Bottom - _outer.Bottom),
            BoxSide.Left => new Vector2(_inner.Left - _outer.Left, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
        ClipOpposite(first, second, third, fourth, width);
        if (!needsCuts)
        {
            return;
        }

        if (side is BoxSide.Bottom or BoxSide.Left)
        {
            (isFirstSoft, isSecondSoft) = (isSecondSoft, isFirstSoft);
        }

        first = first.IncludeEdge();
        second = second.IncludeEdge().Reverse();
        CutHalfCorner(first, second, third.Outer.Outer, fourth.Outer.Outer, isFirstSoft);
        CutHalfCorner(second, first, fourth.Outer.Outer, third.Outer.Outer, isSecondSoft);
    }

    // If the opposite side is far enough away, a rectangle around it is all that has to disappear.
    private void ClipOpposite(Corner first, Corner second, Corner third, Corner fourth, Vector2 width)
    {
        var area = Corner.FindArea(first, second);
        var oppositeArea = Corner.FindArea(third, fourth);
        var isClose = area.Intersects(oppositeArea)
            || area.Contains(third.InnerEdge)
            || area.Contains(fourth.InnerEdge)
            || oppositeArea.Contains(first.InnerEdge)
            || oppositeArea.Contains(second.InnerEdge);
        if (!isClose)
        {
            _list.ClipOut(new RoundedRect(oppositeArea.Include(third.Outer.Outer).Include(fourth.Outer.Outer)));
            return;
        }

        var path = new PaintPathBuilder();
        path.MoveTo(first.Outer.Outer);
        path.LineTo(first.Outer.Start);
        first.Inner.AddTo(path);
        path.LineTo(first.Outer.End + width);
        path.LineTo(second.Outer.Start + width);
        second.Inner.AddTo(path);
        path.LineTo(second.Outer.End);
        path.LineTo(second.Outer.Outer);
        path.Close();
        path.MoveTo(second.Outer.Outer);
        path.LineTo(first.Outer.Outer);
        path.LineTo(first.Outer.Outer + width);
        path.LineTo(second.Outer.Outer + width);
        path.Close();
        _list.ClipPaths([path.Build()]);
    }

    // Removes the half of a corner that belongs to the neighbor. The other corner belongs to the
    // same side and goes in the opposite direction.
    private void CutHalfCorner(Corner corner, Corner other, Vector2 opposite, Vector2 adjacent, bool isSoft)
    {
        var start = corner.Outer.Outer;
        var edge = corner.InnerEdge;

        // If the corners overlap each other, the cut ends where the curve of the other corner
        // begins.
        var otherInner = other.Inner;
        var otherDirection = otherInner.IsConcave
            ? otherInner.FindControlPoint()
            : otherInner.Start;
        if (Lines.Cross(otherInner.End, otherDirection, start, edge) is { } crossing && otherInner.Bounds.Include(crossing) == otherInner.Bounds)
        {
            var oppositeCrossing = Lines.Cross(otherInner.End, otherDirection, other.Outer.Outer, other.Outer.Start) ?? otherInner.Center;
            _list.ClipPolygon([start, crossing, oppositeCrossing, opposite, adjacent, corner.Outer.Start], isSoft, true);
            return;
        }

        var offset = edge - start;
        var end = Lines.Cross(start, edge, opposite + offset, adjacent + offset) ?? opposite;
        _list.ClipPolygon([start - offset, end, adjacent + offset, adjacent - offset], isSoft, true);
    }

    // A corner at the outside of the border and at its inside
    private readonly struct Corner
    {
        public BoxCorner Outer { get; }

        public BoxCorner Inner { get; }

        // Where the edges at the inside would meet if the corner was not round
        public Vector2 InnerEdge { get; }

        public Corner(BoxCorner outer, BoxCorner inner, Vector2 innerEdge)
        {
            Outer = outer;
            Inner = inner;
            InnerEdge = innerEdge;
        }

        // The rectangle around the inside of two corners
        public static PaintRect FindArea(Corner first, Corner second)
        {
            return first.Inner.Bounds.Unite(second.Inner.Bounds).Include(first.InnerEdge).Include(second.InnerEdge);
        }

        public Corner Reverse()
        {
            return new Corner(Outer.Reverse(), Inner.Reverse(), InnerEdge);
        }

        // If the border is wider than the radius, the corner also contains the area between the
        // curve and the inside of the border.
        public Corner IncludeEdge()
        {
            if (Outer.Start == Outer.End || Outer.IsStraight || Inner.IsEmpty)
            {
                return this;
            }

            var side = Inner.End - Inner.Outer;
            var direction = Vector2.Normalize(side);
            var length = float.Max(((InnerEdge - Outer.Outer) * direction).Length(), side.Length());
            var inner = new BoxCorner(
                Inner.Start,
                Inner.Outer,
                Inner.Outer + (direction * length),
                Inner.Start + (direction * length),
                Inner.Curvature);
            return new Corner(Outer, inner, InnerEdge);
        }
    }
}
