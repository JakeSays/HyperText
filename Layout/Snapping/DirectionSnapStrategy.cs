// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Snapping;

// Finds the next place in a direction, for example after the arrow keys, the wheel, or the keys for
// a page
internal sealed class DirectionSnapStrategy : SnapStrategy
{
    // The preferred part of a page that the content moves by
    private const double SmallestPagePart = 0.4;
    private const double PagePart = 0.875;

    private readonly PhysicalOffset _step;

    // Whether the place should be about as far away as the step, and not the first one in the
    // direction.
    private readonly bool _prefersDistance;

    // The preferred distances for the keys that scroll by a page, or null
    private readonly PhysicalSize? _pageSize;
    private readonly bool _onlyAllowsStops;

    public override bool RespectsStops => true;

    // The next place in the direction of the step
    public DirectionSnapStrategy(PhysicalOffset position, PhysicalOffset step)
        : base(position)
    {
        _step = step;
    }

    private DirectionSnapStrategy(PhysicalOffset position, PhysicalOffset step, PhysicalSize? pageSize, bool onlyAllowsStops)
        : base(position)
    {
        _step = step;
        _pageSize = pageSize;
        _prefersDistance = pageSize is not null;
        _onlyAllowsStops = onlyAllowsStops;
    }

    // A place that is about one page away. The direction consists of the numbers -1, 0 and 1, and
    // the page is the visible part of the box.
    public static DirectionSnapStrategy CreateForPage(PhysicalOffset position, PhysicalOffset direction, PhysicalSize pageSize)
    {
        return new DirectionSnapStrategy(position, FindPageStep(direction, pageSize), pageSize, false);
    }

    public static PhysicalOffset FindPageStep(PhysicalOffset direction, PhysicalSize pageSize)
    {
        return new PhysicalOffset(
            FindStep(direction.Left, pageSize.Width),
            FindStep(direction.Top, pageSize.Height));
    }

    // The first area on the way with "scroll-snap-stop: always"
    public static DirectionSnapStrategy CreateForStops(PhysicalOffset position, PhysicalOffset step)
    {
        return new DirectionSnapStrategy(position, step, null, true);
    }

    public override bool Includes(bool isHorizontal)
    {
        return FindPart(_step, isHorizontal) != 0;
    }

    public override double FindIntendedPosition(bool isHorizontal)
    {
        return FindCurrentPosition(isHorizontal) + FindPart(_step, isHorizontal);
    }

    public override double FindBasePosition(bool isHorizontal)
    {
        return _prefersDistance
            ? FindIntendedPosition(isHorizontal)
            : FindCurrentPosition(isHorizontal);
    }

    // The current position consists of whole pixels, but an area does not. So less than a pixel
    // does not count.
    public override bool IsValid(bool isHorizontal, double position)
    {
        var distance = Math.Truncate(position - FindCurrentPosition(isHorizontal));
        return distance != 0 && Math.Sign(distance) == Math.Sign(FindPart(_step, isHorizontal));
    }

    public override bool IsPreferred(bool isHorizontal, double position)
    {
        var distance = Math.Abs(position - FindCurrentPosition(isHorizontal));
        if (_pageSize is not { } pageSize)
        {
            return distance == 0;
        }

        if (!Includes(isHorizontal))
        {
            return true;
        }

        var length = isHorizontal
            ? pageSize.Width.ToNearestInteger()
            : pageSize.Height.ToNearestInteger();
        return distance >= Math.Max(1, (int)(length * SmallestPagePart)) && distance <= Math.Max(1, length);
    }

    public override bool Allows(SnapArea area, bool isHorizontal)
    {
        return base.Allows(area, isHorizontal) && (!_onlyAllowsStops || area.AlwaysStops);
    }

    public override SnapCandidate? Choose(SnapCandidate? closest, SnapCandidate? covering)
    {
        if (closest is null || covering is null)
        {
            return closest ?? covering;
        }

        // For the same area, the intended position is the better one.
        if (_prefersDistance || closest.Area == covering.Area)
        {
            return covering;
        }

        var isForward = _step.Left > LayoutUnit.Zero || _step.Top > LayoutUnit.Zero;
        var isBackward = _step.Left < LayoutUnit.Zero || _step.Top < LayoutUnit.Zero;
        var isCloser = (isForward && closest.Position < covering.Position) || (isBackward && closest.Position > covering.Position);
        return isCloser
            ? closest
            : covering;
    }

    // The better position has the smaller angle to the step.
    public override int Compare(Vector2 first, Vector2 second)
    {
        var basePosition = FindBasePosition();
        var firstDistance = first - basePosition;
        var secondDistance = second - basePosition;
        if (firstDistance != Vector2.Zero && secondDistance != Vector2.Zero)
        {
            var step = new Vector2(_step.Left.ToSingle(), _step.Top.ToSingle());
            var firstShare = Vector2.Dot(step, firstDistance) / firstDistance.Length();
            var secondShare = Vector2.Dot(step, secondDistance) / secondDistance.Length();
            if (firstShare != secondShare)
            {
                return secondShare.CompareTo(firstShare);
            }
        }

        return base.Compare(first, second);
    }

    private static LayoutUnit FindStep(LayoutUnit direction, LayoutUnit length)
    {
        var distance = Math.Max(1, (int)(length.ToNearestInteger() * PagePart));
        return LayoutUnit.FromPixels(Math.Sign(direction.ToDouble()) * distance);
    }
}
