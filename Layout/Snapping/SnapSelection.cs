// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Layout.Snapping;

// Collects the candidates for one direction, and remembers the best of them.
internal sealed class SnapSelection
{
    private readonly SnapContainer _container;
    private readonly SnapStrategy _strategy;
    private readonly bool _isHorizontal;
    private readonly SnapCandidate _other;
    private readonly double _basePosition;
    private readonly double _largestDistance;

    // The distance of the best candidate, and whether the strategy prefers it
    private double _distance;
    private bool _isPreferred;

    public SnapCandidate? Closest { get; private set; }

    // The last argument is the result for the other direction. The user has to see both areas at
    // the same time.
    public SnapSelection(SnapContainer container, SnapStrategy strategy, bool isHorizontal, SnapCandidate other)
    {
        _container = container;
        _strategy = strategy;
        _isHorizontal = isHorizontal;
        _other = other;
        _basePosition = strategy.FindBasePosition(isHorizontal);
        _largestDistance = container.FindLargestDistance(isHorizontal);
        _distance = _largestDistance;
    }

    public void Add(SnapCandidate candidate)
    {
        if (!candidate.IsVisibleWith(_other) || !_strategy.IsValid(_isHorizontal, candidate.Position))
        {
            return;
        }

        var distance = Math.Abs(candidate.Position - _basePosition);
        var isPreferred = _strategy.IsPreferred(_isHorizontal, candidate.Position);
        var isWorse = (_isPreferred && !isPreferred) || (distance > _distance && (_isPreferred || !isPreferred));
        if (distance > _largestDistance || isWorse)
        {
            return;
        }

        var area = candidate.Area!;
        if (distance < _distance || (isPreferred && (!_isPreferred || area.HasFocus)))
        {
            Use(candidate, distance, isPreferred);
            return;
        }

        if (Closest is not { HasFocus: false, Area: { } closestArea })
        {
            return;
        }

        // The first area in the document wins, but not against another one inside of it.
        if (candidate.Position == Closest.Position && area.IsIn(closestArea))
        {
            Use(candidate, distance, isPreferred);
            return;
        }

        var canBeAlternative = _container.Type is { IncludesHorizontal: true, IncludesVertical: true }
            && area.HasBothAlignments
            && isPreferred == _isPreferred;
        if (canBeAlternative)
        {
            AddAlternative(Closest, area);
        }
    }

    private void Use(SnapCandidate candidate, double distance, bool isPreferred)
    {
        Closest = candidate;
        _distance = distance;
        _isPreferred = isPreferred;
    }

    // Remembers the area that is closer in the other direction.
    private void AddAlternative(SnapCandidate closest, SnapArea area)
    {
        if (closest.Alternative is null && closest.Area!.HasBothAlignments)
        {
            closest.SetAlternative(closest.Area, _container.FindPosition(closest.Area, !_isHorizontal));
        }

        var otherPosition = _container.FindPosition(area, !_isHorizontal);
        if (closest.Alternative is { } alternative)
        {
            var otherBasePosition = _strategy.FindBasePosition(!_isHorizontal);
            var distance = Math.Abs(otherBasePosition - otherPosition);
            var alternativeDistance = Math.Abs(otherBasePosition - closest.AlternativeOtherPosition);
            if (distance > alternativeDistance || (distance == alternativeDistance && !area.IsIn(alternative)))
            {
                return;
            }
        }

        closest.SetAlternative(area, otherPosition);
    }
}
