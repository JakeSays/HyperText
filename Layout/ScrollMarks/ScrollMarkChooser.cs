// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;

namespace HyperText.Layout.ScrollMarks;

// Finds the candidates in a box that the user currently sees, in one direction. The standard
// describes this at https://drafts.csswg.org/css-overflow-5/#example-d2ca6884.
internal sealed class ScrollMarkChooser
{
    // At both ends of the content, this part of the visible length is for candidates that cannot
    // scroll to the start of the box.
    private const double ReservedPart = 1.0 / 8;

    private readonly bool _isHorizontal;
    private readonly ScrollState _state;
    private readonly PhysicalOffset _containerOffset;
    private readonly ContentAreaFinder _areas;
    private readonly double _minimum;
    private readonly double _maximum;
    private readonly double _visibleLength;
    private readonly double _position;

    // The offset is the place of the box on the page. The position is that of the content after the
    // current movement.
    public ScrollMarkChooser(ScrollState state, PhysicalOffset containerOffset, PhysicalOffset position, ContentAreaFinder areas, bool isHorizontal)
    {
        _isHorizontal = isHorizontal;
        _state = state;
        _containerOffset = containerOffset;
        _areas = areas;
        _minimum = FindPart(state.Minimum);
        _maximum = FindPart(state.Maximum);
        _position = FindPart(position);
        _visibleLength = AxisRange.Create(state.VisibleArea, isHorizontal).Length.ToNearestInteger();
    }

    // The result contains several candidates if they are at the same place.
    public List<ScrollMarkCandidate> Choose(List<ScrollMarkCandidate> candidates)
    {
        if (_minimum == _maximum)
        {
            return candidates;
        }

        var positions = new Dictionary<ScrollMarkCandidate, double>();
        var displayedCandidates = FindPositions(candidates, positions);

        // If the content starts at the other side, all positions are negative.
        var isForward = _maximum > 0;
        var sortedCandidates = isForward
            ? displayedCandidates.OrderBy(candidate => positions[candidate])
            : displayedCandidates.OrderByDescending(candidate => positions[candidate]);
        return ChooseClosest(sortedCandidates, positions);
    }

    // As in Chrome, the margin counts twice.
    private double? FindTargetPosition(ScrollMarkCandidate candidate)
    {
        if (candidate.Node is null || _areas.Find(candidate.Node, candidate.ColumnIndex) is not { } area)
        {
            return null;
        }

        var style = candidate.Node.Style;
        var margins = ScrollPlacements.FindMargins(style);
        area = area.Move(default(PhysicalOffset) - _containerOffset).Expand(margins + margins);
        var target = AxisRange.Create(area, _isHorizontal);
        var visible = AxisRange.Create(_state.PreferredArea, _isHorizontal);
        var placement = ScrollPlacements.FindForMark(style, _isHorizontal);
        var distance = placement switch
        {
            ScrollPlacement.Start => target.Start - visible.Start,
            ScrollPlacement.Center => (target.Start + target.End - visible.Start - visible.End) / 2,
            ScrollPlacement.End => target.End - visible.End,
            _ => throw new InvalidOperationException($"The placement {placement} is not possible for a mark."),
        };
        return distance.ToDouble() + FindPart(_state.Position);
    }

    // The user can never scroll to some of the candidates, so all of them close to the ends of the
    // content share the reserved parts.
    private List<ScrollMarkCandidate> FindPositions(List<ScrollMarkCandidate> candidates, Dictionary<ScrollMarkCandidate, double> positions)
    {
        var reservedLength = _visibleLength * ReservedPart;
        var displayedCandidates = new List<ScrollMarkCandidate>();
        var first = double.PositiveInfinity;
        var last = double.NegativeInfinity;
        foreach (var candidate in candidates)
        {
            if (FindTargetPosition(candidate) is { } position)
            {
                positions[candidate] = position;
                displayedCandidates.Add(candidate);
                first = Math.Min(first, position);
                last = Math.Max(last, position);
            }
        }

        var startOfEnd = _maximum - reservedLength;
        var originalPositions = displayedCandidates.ConvertAll(candidate => positions[candidate]);
        for (var i = 0; i < displayedCandidates.Count; i++)
        {
            // A box can be in the list several times. In Chrome, its position then changes each
            // time.
            var candidate = displayedCandidates[i];
            if (originalPositions[i] < _minimum + reservedLength)
            {
                positions[candidate] = ((positions[candidate] - first) / (_minimum + reservedLength - first) * reservedLength) + _minimum;
            }
        }

        for (var i = 0; i < displayedCandidates.Count; i++)
        {
            var candidate = displayedCandidates[i];
            if (originalPositions[i] >= _minimum + reservedLength && originalPositions[i] > startOfEnd)
            {
                positions[candidate] = ((positions[candidate] - startOfEnd) / (last - startOfEnd) * reservedLength) + startOfEnd;
            }
        }

        return displayedCandidates;
    }

    // Prefers the last candidate that is not after the current position. The next one only wins if
    // it is closer, and not too far away. If all are after the position, the result is the first
    // one.
    private List<ScrollMarkCandidate> ChooseClosest(IEnumerable<ScrollMarkCandidate> candidates, Dictionary<ScrollMarkCandidate, double> positions)
    {
        var position = Math.Abs(_position);
        var limit = position + (_visibleLength / 2);
        var before = new List<ScrollMarkCandidate>();
        var after = new List<ScrollMarkCandidate>();
        var beforePosition = 0.0;
        var afterPosition = double.PositiveInfinity;
        foreach (var candidate in candidates)
        {
            var candidatePosition = Math.Abs(positions[candidate]);
            if (before.Count == 0)
            {
                beforePosition = candidatePosition;
                before.Add(candidate);
            }
            else if (candidatePosition <= position)
            {
                if (candidatePosition > beforePosition)
                {
                    before.Clear();
                    beforePosition = candidatePosition;
                }

                if (candidatePosition == beforePosition)
                {
                    before.Add(candidate);
                }
            }
            else if (candidatePosition < limit)
            {
                if (candidatePosition < afterPosition)
                {
                    after.Clear();
                    afterPosition = candidatePosition;
                }

                if (candidatePosition == afterPosition)
                {
                    after.Add(candidate);
                }
            }
        }

        return after.Count > 0 && afterPosition - position < position - beforePosition
            ? after
            : before;
    }

    private double FindPart(PhysicalOffset offset)
    {
        return _isHorizontal
            ? offset.Left.ToDouble()
            : offset.Top.ToDouble();
    }
}
