// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Floats;

// The free areas beside floating boxes. A shelf is an area that is open at the bottom, so further
// boxes can still limit it. Below the last box, a shelf with the full width remains. A box that
// extends into a shelf closes the part above it.
internal sealed class ExclusionGeometry
{
    private readonly List<Shelf> _shelves;

    // Sorted by their start
    private readonly List<ClosedArea> _closedAreas = [];

    // This object only contains the boxes from here on.
    public LayoutUnit Limit { get; }

    // Whether the free areas also contain the boxes at their sides. This is only necessary if one
    // of the boxes has a shape.
    public bool KeepsShapes { get; }

    public ExclusionGeometry(LayoutUnit limit, bool keepsShapes)
    {
        Limit = limit;
        KeepsShapes = keepsShapes;
        var shapes = keepsShapes
            ? new ShapedAreas()
            : null;
        _shelves = [new Shelf(LayoutUnit.Minimum, shapes)];
    }

    public void Add(ExclusionArea area)
    {
        // An area that lacks a width does not limit anything.
        if (area.Rect.LineEnd <= area.Rect.LineStart)
        {
            return;
        }

        var end = area.Rect.BlockEnd;
        for (var i = 0; i < _shelves.Count; i++)
        {
            var shelf = _shelves[i];
            var isBetweenShelves = end >= shelf.BlockOffset && (i + 1 >= _shelves.Count || end < _shelves[i + 1].BlockOffset);
            var original = isBetweenShelves
                ? shelf.Clone()
                : null;
            var isBelow = area.Rect.BlockStart > shelf.BlockOffset;
            if (isBelow)
            {
                Close(shelf, area);
            }

            if (isBelow || end > shelf.BlockOffset)
            {
                shelf.Limit(area);
                var isClosedOff = shelf.LineLeft > shelf.LineRight;
                var isLikePrevious = i > 0 && shelf.LineLeft == _shelves[i - 1].LineLeft && shelf.LineRight == _shelves[i - 1].LineRight;
                if (isClosedOff || isLikePrevious)
                {
                    _shelves.RemoveAt(i);
                    i--;
                }
            }

            if (original is not null)
            {
                // The area below the box
                if (end != original.BlockOffset)
                {
                    _shelves.Insert(i + 1, original.CreateBelow(end));
                }

                break;
            }
        }
    }

    public FreeArea FindOpportunity(FlowOffset offset, LayoutUnit availableSize, bool isRightToLeft, LayoutUnit minimumSize)
    {
        foreach (var opportunity in EnumerateOpportunities(offset, availableSize, isRightToLeft))
        {
            var hasFullSize = opportunity.Rect.InlineSize == availableSize && opportunity.Rect.LineStart == offset.Line;
            if (opportunity.Rect.InlineSize >= minimumSize || hasFullSize)
            {
                return opportunity;
            }
        }

        return new FreeArea(new FlowRect(
            new FlowOffset(LayoutUnit.Minimum, LayoutUnit.Minimum),
            new FlowOffset(LayoutUnit.Maximum, LayoutUnit.Maximum)));
    }

    public List<FreeArea> FindOpportunities(FlowOffset offset, LayoutUnit availableSize, bool isRightToLeft)
    {
        return [.. EnumerateOpportunities(offset, availableSize, isRightToLeft)];
    }

    // Both lists are sorted, so this merges them by the position where an area starts.
    private IEnumerable<FreeArea> EnumerateOpportunities(FlowOffset offset, LayoutUnit availableSize, bool isRightToLeft)
    {
        var shelfIndex = 0;
        var areaIndex = 0;
        while (shelfIndex < _shelves.Count)
        {
            var shelf = _shelves[shelfIndex];
            if (areaIndex < _closedAreas.Count)
            {
                var area = _closedAreas[areaIndex];
                if (!area.Intersects(offset, availableSize))
                {
                    areaIndex++;
                    continue;
                }

                var start = LayoutUnit.Max(area.Rect.BlockStart, offset.Block);
                if (start <= LayoutUnit.Max(shelf.BlockOffset, offset.Block))
                {
                    if (area.HasSolidEdges(start))
                    {
                        yield return area.CreateOpportunity(offset, availableSize);
                    }

                    areaIndex++;
                    continue;
                }
            }

            if (shelf.HasSolidEdges(offset.Block, LayoutUnit.Maximum))
            {
                yield return shelf.CreateOpportunity(offset, availableSize, isRightToLeft);
            }

            shelfIndex++;
        }
    }

    // Closes the part of a shelf above a box, if boxes on both sides extend down there and the new
    // box is in the way.
    private void Close(Shelf shelf, ExclusionArea area)
    {
        var start = area.Rect.BlockStart;
        var isOverlapping = area.Side is FloatSide.Left
            ? area.Rect.LineStart <= shelf.LineRight && area.Rect.LineEnd > shelf.LineLeft
            : area.Rect.LineStart < shelf.LineRight && area.Rect.LineEnd >= shelf.LineLeft;
        if (!isOverlapping || !shelf.HasSolidEdges(shelf.BlockOffset, start))
        {
            return;
        }

        var closedArea = new ClosedArea(shelf, start);
        for (var i = _closedAreas.Count - 1; i >= 0; i--)
        {
            if (_closedAreas[i].Rect.BlockStart <= closedArea.Rect.BlockStart)
            {
                _closedAreas.Insert(i + 1, closedArea);
                return;
            }
        }

        _closedAreas.Insert(0, closedArea);
    }

    // Whether one of the boxes at an edge is beside the range. An area that is limited by boxes far
    // above it is not usable. The edge of the whole area is always there, which an empty list
    // stands for.
    private static bool HasSolidEdge(List<Edge> edges, LayoutUnit start, LayoutUnit end)
    {
        if (edges.Count == 0)
        {
            return true;
        }

        foreach (var edge in edges)
        {
            if (edge.End > start && edge.Start < end)
            {
                return true;
            }
        }

        return false;
    }

    // The side of a box
    private readonly struct Edge
    {
        public LayoutUnit Start { get; }

        public LayoutUnit End { get; }

        public Edge(LayoutUnit start, LayoutUnit end)
        {
            Start = start;
            End = end;
        }
    }

    private sealed class Shelf
    {
        public LayoutUnit BlockOffset { get; }

        public LayoutUnit LineLeft { get; private set; } = LayoutUnit.Minimum;

        public LayoutUnit LineRight { get; private set; } = LayoutUnit.Maximum;

        // The boxes that define the left and the right end
        public List<Edge> LeftEdges { get; private set; } = [];

        public List<Edge> RightEdges { get; private set; } = [];

        // All boxes that ever limited this shelf, or null if none of the document has a shape
        public ShapedAreas? Shapes { get; }

        // Whether one of these boxes has a shape.
        public bool HasShapes { get; private set; }

        public Shelf(LayoutUnit blockOffset, ShapedAreas? shapes)
        {
            BlockOffset = blockOffset;
            Shapes = shapes;
        }

        public Shelf Clone()
        {
            return new Shelf(BlockOffset, Shapes?.Clone())
            {
                LineLeft = LineLeft,
                LineRight = LineRight,
                LeftEdges = [.. LeftEdges],
                RightEdges = [.. RightEdges],
                HasShapes = HasShapes,
            };
        }

        // The shelf that remains below an offset, where some of the boxes have already ended. Their
        // shapes do not matter for the lines there.
        public Shelf CreateBelow(LayoutUnit offset)
        {
            var shelf = new Shelf(offset, Shapes)
            {
                LeftEdges = LeftEdges.FindAll(edge => edge.End > offset),
                RightEdges = RightEdges.FindAll(edge => edge.End > offset),
                HasShapes = HasShapes,
            };
            if (shelf.LeftEdges.Count > 0)
            {
                shelf.LineLeft = LineLeft;
            }

            if (shelf.RightEdges.Count > 0)
            {
                shelf.LineRight = LineRight;
            }

            return shelf;
        }

        public void Limit(ExclusionArea area)
        {
            Shapes?.Add(area);
            HasShapes |= area.Shape is not null;
            var edge = new Edge(area.Rect.BlockStart, area.Rect.BlockEnd);
            if (area.Side is FloatSide.Left)
            {
                if (area.Rect.LineEnd < LineLeft)
                {
                    return;
                }

                if (area.Rect.LineEnd > LineLeft)
                {
                    LeftEdges.Clear();
                }

                LineLeft = area.Rect.LineEnd;
                LeftEdges.Add(edge);
                return;
            }

            if (area.Rect.LineStart > LineRight)
            {
                return;
            }

            if (area.Rect.LineStart < LineRight)
            {
                RightEdges.Clear();
            }

            LineRight = area.Rect.LineStart;
            RightEdges.Add(edge);
        }

        public bool HasSolidEdges(LayoutUnit start, LayoutUnit end)
        {
            return HasSolidEdge(LeftEdges, start, end) && HasSolidEdge(RightEdges, start, end);
        }

        public FreeArea CreateOpportunity(FlowOffset offset, LayoutUnit availableSize, bool isRightToLeft)
        {
            var left = LayoutUnit.Max(LineLeft, offset.Line);
            var right = LayoutUnit.Min(LineRight, offset.Line + availableSize);
            if (isRightToLeft)
            {
                left = LayoutUnit.Min(left, right);
            }
            else
            {
                right = LayoutUnit.Max(right, left);
            }

            var rect = new FlowRect(
                new FlowOffset(left, LayoutUnit.Max(BlockOffset, offset.Block)),
                new FlowOffset(right, LayoutUnit.Maximum));
            return new FreeArea(rect, CopyShapes());
        }

        // The shelf changes when another box follows, but the areas that it handed out stay the
        // same.
        public ShapedAreas? CopyShapes()
        {
            return HasShapes
                ? Shapes?.Clone()
                : null;
        }
    }

    // An area with boxes on both sides or at least another box below it
    private sealed class ClosedArea
    {
        private readonly List<Edge> _leftEdges;
        private readonly List<Edge> _rightEdges;
        private readonly ShapedAreas? _shapes;

        public FlowRect Rect { get; }

        public ClosedArea(Shelf shelf, LayoutUnit end)
        {
            Rect = new FlowRect(new FlowOffset(shelf.LineLeft, shelf.BlockOffset), new FlowOffset(shelf.LineRight, end));
            _shapes = shelf.CopyShapes();
            _leftEdges = [.. shelf.LeftEdges];
            _rightEdges = [.. shelf.RightEdges];
        }

        public bool Intersects(FlowOffset offset, LayoutUnit availableSize)
        {
            return Rect.LineEnd >= offset.Line && Rect.LineStart <= offset.Line + availableSize && Rect.BlockEnd > offset.Block;
        }

        public bool HasSolidEdges(LayoutUnit start)
        {
            return HasSolidEdge(_leftEdges, start, Rect.BlockEnd) && HasSolidEdge(_rightEdges, start, Rect.BlockEnd);
        }

        public FreeArea CreateOpportunity(FlowOffset offset, LayoutUnit availableSize)
        {
            var start = new FlowOffset(LayoutUnit.Max(Rect.LineStart, offset.Line), LayoutUnit.Max(Rect.BlockStart, offset.Block));
            var end = new FlowOffset(LayoutUnit.Min(Rect.LineEnd, offset.Line + availableSize), Rect.BlockEnd);
            return new FreeArea(new FlowRect(start, end), _shapes);
        }
    }
}
