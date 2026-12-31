// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;

namespace HyperText.Style.Animations.Timelines;

// What the last layout found out about a timeline. All positions are distances from the start of
// the content, in pixels of the screen.
internal readonly struct TimelineState : IEquatable<TimelineState>
{
    // The state of a timeline that does not exist, in contrast to one that lacks a position
    public static readonly TimelineState Missing = new(true, 0, 0, 0, 0, 0, 0);

    // The end of the content counts as visible even if a part of a pixel is missing.
    private const double LimitTolerance = 0.5;

    public bool IsMissing { get; }

    // The scroll position
    public double Position { get; }

    // The last possible scroll position. The first one is zero.
    public double Limit { get; }

    // The positions at which the timeline starts and ends. For an element on its way, they can be
    // outside of the limits.
    public double Start { get; }

    public double End { get; }

    // How far the user scrolls until an element is completely visible, and then from its first cut
    // to its end. Both are zero for a scroll container.
    public double EntryDistance { get; }

    public double ExitDistance { get; }

    // Whether the user can move the timeline. Otherwise, animations do not have any effect.
    public bool IsActive => End > Start;

    // Which part of the timeline is finished. The number is below 0 or above 1 outside of the
    // timeline.
    public double Progress => (Position - Start) / (End - Start);

    private bool HasParts => EntryDistance != 0 || ExitDistance != 0;

    public TimelineState(double position, double limit, double start, double end, double entryDistance = 0, double exitDistance = 0)
        : this(false, position, limit, start, end, entryDistance, exitDistance)
    {
    }

    private TimelineState(bool isMissing, double position, double limit, double start, double end, double entryDistance, double exitDistance)
    {
        IsMissing = isMissing;
        Position = position;
        Limit = limit;
        Start = start;
        End = end;
        EntryDistance = entryDistance;
        ExitDistance = exitDistance;
    }

    // Finds the part of the timeline at which a place such as "entry 25%" is. The result can be
    // below 0 or above 1.
    public double FindProgress(TimelineBoundary boundary)
    {
        if (!IsActive)
        {
            return 0;
        }

        var start = Start;
        var end = End;
        if (HasParts && boundary.RangeName is { } name)
        {
            FindRange(name, out start, out end);
        }

        // The layout counts 64 parts of a pixel.
        const double Precision = 64;
        var offset = Math.Truncate(boundary.Offset.Resolve((float)(end - start)) * Precision) / Precision;
        return (start + offset - Start) / (End - Start);
    }

    // Whether a part of the timeline is at the first scroll position or before it.
    public bool IsAtFirstPosition(double progress)
    {
        return FindPosition(progress) <= LimitTolerance;
    }

    // Whether a part of the timeline is at the last scroll position or after it.
    public bool IsAtLastPosition(double progress)
    {
        return FindPosition(progress) >= Limit - LimitTolerance;
    }

    public double FindPosition(double progress)
    {
        return Start + (progress * (End - Start));
    }

    // Whether both only differ in the scroll position.
    public bool HasSameRange(TimelineState other)
    {
        return IsMissing == other.IsMissing
            && Limit == other.Limit
            && Start == other.Start
            && End == other.End
            && EntryDistance == other.EntryDistance
            && ExitDistance == other.ExitDistance;
    }

    public bool Equals(TimelineState other)
    {
        return Position == other.Position && HasSameRange(other);
    }

    public override bool Equals(object? obj)
    {
        return obj is TimelineState other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(IsMissing, Position, Limit, Start, End, EntryDistance, ExitDistance);
    }

    public static bool operator ==(TimelineState left, TimelineState right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(TimelineState left, TimelineState right)
    {
        return !left.Equals(right);
    }

    // Finds the scroll positions for a part of the way of an element.
    private void FindRange(CssValueKeyword name, out double start, out double end)
    {
        // The positions at which the end of the element becomes visible, and at which its start is
        // not visible anymore. An element that is larger than the visible part has them in the
        // opposite order.
        var entryEnd = Start + EntryDistance;
        var exitStart = End - ExitDistance;
        switch (name)
        {
            case CssValueKeyword.Cover:
                start = Start;
                end = End;
                break;
            case CssValueKeyword.Contain:
                start = double.Min(exitStart, entryEnd);
                end = double.Max(exitStart, entryEnd);
                break;
            case CssValueKeyword.Entry:
                start = Start;
                end = double.Min(exitStart, entryEnd);
                break;
            case CssValueKeyword.EntryCrossing:
                start = Start;
                end = entryEnd;
                break;
            case CssValueKeyword.Exit:
                start = double.Max(exitStart, entryEnd);
                end = End;
                break;
            case CssValueKeyword.ExitCrossing:
                start = exitStart;
                end = End;
                break;
            case CssValueKeyword.Scroll:
                start = 0;
                end = Limit;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "The word does not describe a part of a timeline.");
        }
    }
}
