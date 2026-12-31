// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Snapping;

// A box with the property "scroll-snap-type", together with all areas at which its content can
// stop. All coordinates start at the corner of the box.
internal sealed class SnapContainer
{
    // As in Chrome, an area is close with "scroll-snap-type: proximity" if it is less than this
    // part of the visible one away.
    private const double ProximityPart = 1.0 / 3;

    private readonly PhysicalRect _port;
    private readonly PhysicalOffset _minimum;
    private readonly PhysicalOffset _maximum;

    public SnapType Type { get; }

    // Whether the lines in the box are horizontal.
    public bool HasHorizontalLines { get; }

    public ImmutableArray<SnapArea> Areas { get; }

    // The areas at which the content has stopped
    public SnapTargets Targets { get; }

    // The port is the visible part of the box between the "scroll-padding", and the other two are
    // the limits of the scroll position.
    public SnapContainer(
        SnapType type,
        PhysicalRect port,
        PhysicalOffset minimum,
        PhysicalOffset maximum,
        bool hasHorizontalLines,
        ImmutableArray<SnapArea> areas,
        SnapTargets targets)
    {
        Type = type;
        _port = port;
        _minimum = minimum;
        _maximum = maximum;
        HasHorizontalLines = hasHorizontalLines;
        Areas = areas;
        Targets = targets;
    }

    // The same container with other targets. Those that do not exist anymore are left out.
    public SnapContainer(SnapContainer other, SnapTargets targets)
        : this(other.Type, other._port, other._minimum, other._maximum, other.HasHorizontalLines, other.Areas, other.KeepExisting(targets))
    {
    }

    public SnapPosition Find(SnapStrategy strategy)
    {
        return new SnapSearch(this, strategy).Find();
    }

    // Whether nothing has changed since another layout, so that the content can stay where it is.
    public bool HasSameAreas(SnapContainer other)
    {
        return Type.Equals(other.Type)
            && _port == other._port
            && _minimum == other._minimum
            && _maximum == other._maximum
            && HasHorizontalLines == other.HasHorizontalLines
            && Areas.AsSpan().SequenceEqual(other.Areas.AsSpan());
    }

    public SnapRange FindPort(bool isHorizontal)
    {
        return SnapRange.Create(_port, isHorizontal);
    }

    // The possible scroll positions
    public SnapRange FindLimits(bool isHorizontal)
    {
        return isHorizontal
            ? new SnapRange(_minimum.Left.ToDouble(), _maximum.Left.ToDouble())
            : new SnapRange(_minimum.Top.ToDouble(), _maximum.Top.ToDouble());
    }

    // How far an area can be away
    public double FindLargestDistance(bool isHorizontal)
    {
        return Type.IsMandatory
            ? double.PositiveInfinity
            : FindPort(isHorizontal).Length * ProximityPart;
    }

    // With "pair", only areas with an alignment in both directions count.
    public bool Allows(SnapArea area)
    {
        return !Type.IsPair || area.HasBothAlignments;
    }

    public SnapCandidate CreateCandidate(SnapArea area, bool isHorizontal)
    {
        return new SnapCandidate(
            area,
            FindPosition(area, isHorizontal),
            area.FindRange(!isHorizontal),
            FindPort(!isHorizontal),
            FindLimits(!isHorizontal));
    }

    // The scroll position at which the edges of the area and of the visible part meet
    public double FindPosition(SnapArea area, bool isHorizontal)
    {
        var range = area.FindRange(isHorizontal);
        var port = FindPort(isHorizontal);
        var position = area.FindAlignment(isHorizontal) switch
        {
            SnapAlignment.Start => range.Start - port.Start,
            SnapAlignment.Center => range.Center - port.Center,
            SnapAlignment.End => range.End - port.End,
            SnapAlignment.None => throw new ArgumentException("The area does not have an alignment in this direction.", nameof(area)),
            _ => throw new InvalidOperationException($"The alignment {area.FindAlignment(isHorizontal)} is not defined."),
        };
        return FindLimits(isHorizontal).Limit(position);
    }

    private SnapTargets KeepExisting(SnapTargets targets)
    {
        var hasHorizontal = false;
        var hasVertical = false;
        foreach (var area in Areas)
        {
            hasHorizontal |= targets.Horizontal is { } horizontal && area.Target.Equals(horizontal);
            hasVertical |= targets.Vertical is { } vertical && area.Target.Equals(vertical);
        }

        var horizontalTarget = hasHorizontal
            ? targets.Horizontal
            : null;
        var verticalTarget = hasVertical
            ? targets.Vertical
            : null;
        return new SnapTargets(horizontalTarget, verticalTarget);
    }
}
