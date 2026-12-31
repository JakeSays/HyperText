// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Layout.Snapping;

// A scroll position in one direction at which an area is in the right place
internal sealed class SnapCandidate
{
    // The visible part and the possible scroll positions in the other direction
    private readonly SnapRange _otherPort;
    private readonly SnapRange _otherLimits;

    // Where the area is in the other direction, or null if the candidate is only the start of the
    // search
    private SnapRange? _otherRange;

    public double Position { get; }

    public SnapArea? Area { get; private set; }

    public bool HasFocus => Area is { HasFocus: true };

    // Another area for the same position, which is the better choice if the position in the other
    // direction also fits. Null stands for none.
    public SnapArea? Alternative { get; private set; }

    public double AlternativeOtherPosition { get; private set; }

    // The positions in the other direction at which the user can see the area, or null if there are
    // none
    public SnapRange? OtherPositions => _otherRange is { } range
        ? new SnapRange(range.Start - _otherPort.End, range.End - _otherPort.Start).Intersect(_otherLimits)
        : _otherLimits;

    // The start of a search in the other direction. Everything in the visible part is possible.
    public SnapCandidate(double position, SnapRange otherLimits)
    {
        Position = position;
        _otherLimits = otherLimits;
    }

    public SnapCandidate(SnapArea area, double position, SnapRange otherRange, SnapRange otherPort, SnapRange otherLimits)
    {
        Area = area;
        Position = position;
        _otherRange = otherRange;
        _otherPort = otherPort;
        _otherLimits = otherLimits;
    }

    // The same area at another position
    public SnapCandidate(SnapCandidate other, double position)
    {
        Area = other.Area;
        Position = position;
        _otherRange = other._otherRange;
        _otherPort = other._otherPort;
        _otherLimits = other._otherLimits;
    }

    // Whether the user can see the areas of both candidates, one for each direction, if the content
    // stops at both of them.
    public bool IsVisibleWith(SnapCandidate other)
    {
        return OtherPositions is { } positions
            && positions.Contains(other.Position)
            && other.OtherPositions is { } otherPositions
            && otherPositions.Contains(Position);
    }

    // Adds another area that is also as large as the visible part at this position.
    public void Unite(SnapCandidate other)
    {
        _otherRange = _otherRange is { } range && other._otherRange is { } otherRange
            ? range.Unite(otherRange)
            : _otherRange;
        if (other.HasFocus)
        {
            Area = other.Area;
        }
    }

    public void SetAlternative(SnapArea area, double otherPosition)
    {
        Alternative = area;
        AlternativeOtherPosition = otherPosition;
    }

    public void UseAlternative()
    {
        Area = Alternative;
    }
}
