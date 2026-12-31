// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Snapping;

// Finds the best place to stop for the content of a box:
// https://drafts.csswg.org/css-scroll-snap-1/#choosing
internal sealed class SnapSearch
{
    // Areas count as if they were at the right place if less than this number of pixels is missing.
    private const double Tolerance = 1;

    private readonly SnapContainer _container;
    private readonly SnapStrategy _strategy;

    public SnapSearch(SnapContainer container, SnapStrategy strategy)
    {
        _container = container;
        _strategy = strategy;
    }

    public SnapPosition Find()
    {
        var includesHorizontal = _strategy.Includes(true) && _container.Type.IncludesHorizontal;
        var includesVertical = _strategy.Includes(false) && _container.Type.IncludesVertical;
        if (!includesHorizontal && !includesVertical)
        {
            // The content has only moved in a direction that lacks areas, so it is still at the
            // same ones in the other direction.
            return new SnapPosition(null, _container.Targets);
        }

        var horizontal = includesHorizontal
            ? FindFirst(true)
            : null;
        var vertical = includesVertical
            ? FindFirst(false)
            : null;
        if (horizontal is null && vertical is null)
        {
            var hiddenArea = includesHorizontal && includesVertical && !_strategy.RespectsStops
                ? FindHiddenArea()
                : null;
            return hiddenArea ?? new SnapPosition(null, default);
        }

        if (_container.Type.IsPair)
        {
            UseSameArea(ref horizontal, ref vertical);
        }

        if (includesHorizontal && includesVertical && !(horizontal is not null && vertical is not null && horizontal.IsVisibleWith(vertical)))
        {
            // The user has to see both areas. One of them stays, and the other direction looks for
            // something that fits.
            if (KeepsHorizontal(horizontal, vertical))
            {
                vertical = FindClosest(false, horizontal!);
            }
            else
            {
                horizontal = FindClosest(true, vertical!);
            }
        }

        // These need the final positions in both directions.
        ChooseAlternative(vertical, horizontal, true);
        ChooseAlternative(horizontal, vertical, false);
        return new SnapPosition(
            CreatePosition(
                horizontal?.Position ?? _strategy.FindCurrentPosition(true),
                vertical?.Position ?? _strategy.FindCurrentPosition(false)),
            new SnapTargets(
                horizontal?.Area?.Target ?? _container.Targets.Horizontal,
                vertical?.Area?.Target ?? _container.Targets.Vertical));
    }

    // The result in one direction, if the content only moves in this one
    private SnapCandidate? FindFirst(bool isHorizontal)
    {
        var otherPosition = _container.FindLimits(!isHorizontal).Limit(_strategy.FindBasePosition(!isHorizontal));
        var other = new SnapCandidate(otherPosition, _container.FindLimits(isHorizontal));
        var target = _strategy.PrefersTargets
            ? FindTarget(isHorizontal, other)
            : null;
        return target ?? FindClosest(isHorizontal, other);
    }

    // The area at which the content has stopped before, or null
    private SnapCandidate? FindTarget(bool isHorizontal, SnapCandidate other)
    {
        if (_container.Targets.Find(isHorizontal) is not { } target)
        {
            return null;
        }

        foreach (var area in _container.Areas)
        {
            if (!area.Target.Equals(target) || !Allows(area, isHorizontal))
            {
                continue;
            }

            // The user can be anywhere in a large area, and also at a smaller area inside of it.
            var candidate = _container.CreateCandidate(area, isHorizontal);
            return CanCover(area, isHorizontal)
                ? FindClosest(isHorizontal, other, true, area.FindRange(isHorizontal)) ?? candidate
                : candidate;
        }

        return null;
    }

    private SnapCandidate? FindClosest(bool isHorizontal, SnapCandidate other)
    {
        var result = FindClosest(isHorizontal, other, true, null);
        if (result is not null && _strategy.RespectsStops)
        {
            // An area on the way can prevent that the user skips it.
            var position = CreatePosition(_strategy.FindCurrentPosition(true), _strategy.FindCurrentPosition(false));
            var end = CreatePosition(_strategy.FindIntendedPosition(true), _strategy.FindIntendedPosition(false));
            var search = new SnapSearch(_container, DirectionSnapStrategy.CreateForStops(position, end - position));
            var stop = search.FindClosest(isHorizontal, other, false, null);
            var start = _strategy.FindCurrentPosition(isHorizontal);
            return stop is not null && Math.Abs(stop.Position - start) <= Math.Abs(result.Position - start)
                ? stop
                : result;
        }

        if (result is not null || !_container.Type.IsMandatory || !_strategy.HasDirection)
        {
            return result;
        }

        // The content has to stop at an area, even if it is in the other direction.
        var currentPosition = CreatePosition(_strategy.FindCurrentPosition(true), _strategy.FindCurrentPosition(false));
        var endStrategy = new EndSnapStrategy(currentPosition, _strategy.Includes(true), _strategy.Includes(false));
        return new SnapSearch(_container, endStrategy).FindClosest(isHorizontal, other, true, null);
    }

    // The range is that of a large area if only the areas in it count, or null.
    private SnapCandidate? FindClosest(bool isHorizontal, SnapCandidate other, bool includesCovering, SnapRange? limit)
    {
        var selection = new SnapSelection(_container, _strategy, isHorizontal, other);
        var intendedPosition = _strategy.FindIntendedPosition(isHorizontal);
        SnapCandidate? covering = null;
        foreach (var area in _container.Areas)
        {
            if (!Allows(area, isHorizontal) || (limit is { } range && !range.Overlaps(area.FindRange(isHorizontal))))
            {
                continue;
            }

            var candidate = _container.CreateCandidate(area, isHorizontal);
            selection.Add(candidate);
            if (!includesCovering
                || !CanCover(area, isHorizontal)
                || CoveringSnapFinder.Find(_container, candidate, isHorizontal, intendedPosition) is not { } coveringCandidate)
            {
                continue;
            }

            if (coveringCandidate.Position != intendedPosition)
            {
                // The content has to move, so this is like any other place to stop.
                selection.Add(coveringCandidate);
            }
            else if (covering is null)
            {
                covering = coveringCandidate;
            }
            else
            {
                covering.Unite(coveringCandidate);
            }
        }

        return _strategy.Choose(selection.Closest, covering);
    }

    // Whether the area is at least as large as the visible part.
    private bool CanCover(SnapArea area, bool isHorizontal)
    {
        return area.FindRange(isHorizontal).Length >= _container.FindPort(isHorizontal).Length;
    }

    private bool Allows(SnapArea area, bool isHorizontal)
    {
        return _strategy.Allows(area, isHorizontal) && _container.Allows(area);
    }

    // Searches everywhere for an area that needs a movement in both directions. The one with the
    // shortest way in the vertical direction wins.
    private SnapPosition? FindHiddenArea()
    {
        SnapPosition? result = null;
        var smallestHorizontal = double.PositiveInfinity;
        var smallestVertical = double.PositiveInfinity;
        foreach (var area in _container.Areas)
        {
            if (!_strategy.Allows(area, true) || !_strategy.Allows(area, false))
            {
                continue;
            }

            var horizontalPosition = _container.FindPosition(area, true);
            var verticalPosition = _container.FindPosition(area, false);
            var horizontalDistance = horizontalPosition - _strategy.FindCurrentPosition(true);
            var verticalDistance = verticalPosition - _strategy.FindCurrentPosition(false);
            if (Math.Abs(horizontalDistance) > _container.FindLargestDistance(true) || Math.Abs(verticalDistance) > _container.FindLargestDistance(false))
            {
                continue;
            }

            horizontalDistance = FindDistanceFromPort(horizontalDistance, true);
            verticalDistance = FindDistanceFromPort(verticalDistance, false);
            if (verticalDistance < smallestVertical || (verticalDistance == smallestVertical && horizontalDistance < smallestHorizontal))
            {
                smallestHorizontal = horizontalDistance;
                smallestVertical = verticalDistance;
                result = new SnapPosition(CreatePosition(horizontalPosition, verticalPosition), new SnapTargets(area.Target, area.Target));
            }
        }

        return result;
    }

    // How far a place is outside of a range with the length of the visible part
    private double FindDistanceFromPort(double distance, bool isHorizontal)
    {
        return Math.Max(0, Math.Max(-distance, distance - _container.FindPort(isHorizontal).Length));
    }

    // Uses the better one of two areas for both directions.
    private void UseSameArea(ref SnapCandidate? horizontal, ref SnapCandidate? vertical)
    {
        horizontal ??= _container.CreateCandidate(vertical!.Area!, true);
        vertical ??= _container.CreateCandidate(horizontal.Area!, false);
        if (horizontal.Area == vertical.Area)
        {
            return;
        }

        var verticalOfFirst = _container.CreateCandidate(horizontal.Area!, false);
        var horizontalOfSecond = _container.CreateCandidate(vertical.Area!, true);
        var comparison = _strategy.Compare(
            new Vector2((float)horizontal.Position, (float)verticalOfFirst.Position),
            new Vector2((float)horizontalOfSecond.Position, (float)vertical.Position));
        if (comparison > 0 || (comparison == 0 && _container.HasHorizontalLines))
        {
            horizontal = horizontalOfSecond;
        }
        else
        {
            vertical = verticalOfFirst;
        }
    }

    // Whether the result for the horizontal direction is more important than the other one. One of
    // them can be null.
    private bool KeepsHorizontal(SnapCandidate? horizontal, SnapCandidate? vertical)
    {
        if (horizontal is null || vertical is null)
        {
            return horizontal is not null;
        }

        if (!_strategy.PrefersTargets)
        {
            return Math.Abs(horizontal.Position - _strategy.FindBasePosition(true)) <= Math.Abs(vertical.Position - _strategy.FindBasePosition(false));
        }

        // The content follows the direction in which it has stopped before, then the focus, and
        // then the direction of the blocks.
        var targets = _container.Targets;
        if (targets.Horizontal is null || targets.Vertical is null)
        {
            return targets.Horizontal is not null;
        }

        if (horizontal.HasFocus || vertical.HasFocus)
        {
            return horizontal.HasFocus;
        }

        return !_container.HasHorizontalLines;
    }

    // Another area with the same position is the better one if it is also at the right place in the
    // other direction. The last argument is this direction.
    private void ChooseAlternative(SnapCandidate? candidate, SnapCandidate? other, bool isOtherHorizontal)
    {
        if (candidate?.Alternative is null)
        {
            return;
        }

        var otherPosition = other?.Position ?? _container.FindLimits(isOtherHorizontal).Limit(_strategy.FindCurrentPosition(isOtherHorizontal));
        if (Math.Abs(otherPosition - candidate.AlternativeOtherPosition) <= Tolerance)
        {
            candidate.UseAlternative();
        }
    }

    // The positions of a box are whole pixels.
    private static PhysicalOffset CreatePosition(double left, double top)
    {
        return new PhysicalOffset(LayoutUnit.FromPixels(Math.Floor(left + 0.5)), LayoutUnit.FromPixels(Math.Floor(top + 0.5)));
    }
}
