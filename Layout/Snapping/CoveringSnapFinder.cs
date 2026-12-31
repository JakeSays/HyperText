// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Layout.Snapping;

// Finds a position in an area that is larger than the visible part. The user can scroll freely
// inside of it, but smaller areas in it can be in the way.
internal sealed class CoveringSnapFinder
{
    private readonly SnapCandidate _candidate;
    private readonly SnapAlignment _alignment;
    private readonly SnapRange _area;
    private readonly SnapRange _port;
    private readonly double _intendedPosition;

    private CoveringSnapFinder(SnapCandidate candidate, SnapAlignment alignment, SnapRange area, SnapRange port, double intendedPosition)
    {
        _candidate = candidate;
        _alignment = alignment;
        _area = area;
        _port = port;
        _intendedPosition = intendedPosition;
    }

    // The candidate is the usual position of the area. The result is null if the visible part does
    // not fit anywhere.
    public static SnapCandidate? Find(SnapContainer container, SnapCandidate candidate, bool isHorizontal, double intendedPosition)
    {
        var area = candidate.Area!;
        var finder = new CoveringSnapFinder(
            candidate,
            area.FindAlignment(isHorizontal),
            area.FindRange(isHorizontal),
            container.FindPort(isHorizontal),
            intendedPosition);
        return finder.Find(container, isHorizontal);
    }

    private SnapCandidate? Find(SnapContainer container, bool isHorizontal)
    {
        // The free parts of the area above the areas in the way, between them, and below them
        var visiblePart = new SnapRange(_intendedPosition + _port.Start, _intendedPosition + _port.End);
        var before = _area;
        var after = _area;
        SnapRange? between = _area;
        foreach (var other in container.Areas)
        {
            var range = other.FindRange(isHorizontal);
            if (range.Start > _area.End || range.End < _area.Start || range.Contains(_area))
            {
                continue;
            }

            before = range.End < visiblePart.Start
                ? new SnapRange(Math.Max(before.Start, range.End), before.End)
                : new SnapRange(before.Start, Math.Min(before.End, range.Start));
            after = range.Start > visiblePart.End
                ? new SnapRange(after.Start, Math.Min(after.End, range.Start))
                : new SnapRange(Math.Max(after.Start, range.End), after.End);
            between = LimitBetween(between, range, visiblePart);
        }

        if (between is { } free && Create(free) is { } result)
        {
            return result;
        }

        var candidateBefore = Create(before);
        var candidateAfter = Create(after);
        if (candidateBefore is null || candidateAfter is null)
        {
            return candidateBefore ?? candidateAfter;
        }

        return Math.Abs(candidateBefore.Position - _intendedPosition) < Math.Abs(candidateAfter.Position - _intendedPosition)
            ? candidateBefore
            : candidateAfter;
    }

    // Removes another area from the free part, which becomes null if the other one is in the middle
    // of the visible part.
    private static SnapRange? LimitBetween(SnapRange? between, SnapRange other, SnapRange visiblePart)
    {
        if (between is not { } range || other.Contains(visiblePart) || visiblePart.Contains(other))
        {
            return null;
        }

        return other.Start <= visiblePart.Start
            ? new SnapRange(Math.Max(range.Start, other.End), range.End)
            : new SnapRange(range.Start, Math.Min(range.End, other.Start));
    }

    // The best position for the visible part in a free part of the area
    private SnapCandidate? Create(SnapRange free)
    {
        if (free.Length <= 0)
        {
            return null;
        }

        var positions = new SnapRange(free.Start - _port.Start, free.End - _port.End);
        if (positions.Length > 0)
        {
            return new SnapCandidate(_candidate, positions.Limit(_intendedPosition));
        }

        // The visible part is too large. The user still has to be able to see the free part, so its
        // edge counts.
        var areaPositions = new SnapRange(_area.Start - _port.Start, _area.End - _port.End);
        if (areaPositions.Length < 0)
        {
            return null;
        }

        var position = _alignment switch
        {
            SnapAlignment.Start => positions.Start,
            SnapAlignment.Center => positions.Center,
            SnapAlignment.End => positions.End,
            SnapAlignment.None => throw new InvalidOperationException("The area does not have an alignment in this direction."),
            _ => throw new InvalidOperationException($"The alignment {_alignment} is not defined."),
        };
        return new SnapCandidate(_candidate, areaPositions.Limit(position));
    }
}
