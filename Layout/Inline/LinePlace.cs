// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Threading;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Inline;

// Searches a place for a line beside or below floating boxes. Beside a shape, the width depends on
// the height of the line, which is only known after the line has been filled.
internal sealed class LinePlace
{
    private readonly ConstraintSpace _space;
    private readonly List<FreeArea> _areas;

    // The distance from the start of the area. The line only moves down inside of an area if the
    // area has shapes.
    private LayoutUnit _distance;

    private LayoutUnit _lineHeight;
    private LayoutUnit? _previousLineHeight;

    // The number of the area
    public int Index { get; private set; }

    public bool IsLast => Index == _areas.Count - 1;

    public bool IsPastEnd => Index >= _areas.Count;

    // The areas go from the top to the bottom, and the last one always has the full width.
    public LinePlace(ConstraintSpace space, List<FreeArea> areas)
    {
        _space = space;
        _areas = areas;
    }

    public LineOpportunity CreateOpportunity()
    {
        return CreateOpportunity(_lineHeight);
    }

    // Moves on because the content was wider than the line. Beside shapes, the next attempt is one
    // pixel below, or at the next wider place.
    public void MoveDown(LineOpportunity opportunity, CancellationToken cancellationToken)
    {
        const int CancellationInterval = 256;
        var area = _areas[Index];
        var attemptCount = 0;
        while (area.Shapes is not null && _distance < area.Rect.BlockSize && !area.Shapes.IsBelowAll(area.Rect.BlockStart + _distance))
        {
            _distance += LayoutUnit.FromPixels(1);
            _previousLineHeight = null;
            _lineHeight = default;
            if (CreateOpportunity(default).AvailableSize > opportunity.AvailableSize)
            {
                return;
            }

            attemptCount++;
            if (attemptCount % CancellationInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }
        }

        MoveToNextArea();
    }

    // Reports the height of a finished line. Returns true if the line has to be filled again,
    // because this height leaves another width.
    public bool ChangeLineHeight(LineOpportunity opportunity, LayoutUnit height)
    {
        if (_areas[Index].Shapes is null)
        {
            return false;
        }

        // The height can alternate between two numbers. The width only gets smaller then, so that
        // this ends.
        var newSize = CreateOpportunity(height).AvailableSize;
        var usesNewSize = _previousLineHeight == height
            ? newSize < opportunity.AvailableSize
            : newSize != opportunity.AvailableSize;
        if (usesNewSize)
        {
            _previousLineHeight = _lineHeight;
            _lineHeight = height;
        }

        return usesNewSize;
    }

    // Moves on to the next area if the line does not fit into this one. The result is true if this
    // happened.
    public bool LeaveIfTooHigh(LayoutUnit height)
    {
        if (height + _distance <= _areas[Index].Rect.BlockSize)
        {
            return false;
        }

        MoveToNextArea();
        return true;
    }

    private void MoveToNextArea()
    {
        Index++;
        _distance = default;
        _lineHeight = default;
        _previousLineHeight = null;
    }

    private LineOpportunity CreateOpportunity(LayoutUnit lineHeight)
    {
        return new LineOpportunity(
            _areas[Index],
            _space.FlowOffset.Line,
            _space.AvailableSize.Inline,
            _space.Direction.IsRightToLeft,
            lineHeight,
            _distance);
    }
}
