// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Scrolling;
using HyperText.Style.Animations.Timelines;

namespace HyperText.Layout.Timelines;

// Makes a "view()" timeline longer for an element in a sticky box: the element does not move while
// the box stays at an edge.
internal static class StickyTimeline
{
    // The place is that of the element before the box moves, in the same coordinates as the box. As
    // in Chrome, only the closest sticky box counts.
    public static TimelineState Extend(TimelineState state, StickyAxis box, double place, double size, double visibleSize)
    {
        var start = state.Start;
        var end = state.End;
        var entryDistance = state.EntryDistance;
        var exitDistance = state.ExitDistance;
        if (box.StartInset is { } startInset)
        {
            var distance = (box.Container.End - box.Box.End).ToDouble();
            var range = FindRange(startInset.ToDouble(), box.Box.Start.ToDouble(), visibleSize, size, place);
            start += range is StickyRange.BeforeEntry
                ? distance
                : 0;
            entryDistance += IsInEntry(range)
                ? distance
                : 0;
            exitDistance += IsInExit(range)
                ? distance
                : 0;
            end += range is StickyRange.AfterExit
                ? 0
                : distance;
        }

        if (box.EndInset is { } endInset)
        {
            // The box moves back toward the start of its container, so this distance is negative.
            var distance = (box.Container.Start - box.Box.Start).ToDouble();
            var stickyPlace = visibleSize - endInset.ToDouble() - box.Box.Length.ToDouble();
            var range = FindRange(stickyPlace, box.Box.Start.ToDouble(), visibleSize, size, place);
            start += range is StickyRange.BeforeEntry
                ? 0
                : distance;
            entryDistance -= IsInEntry(range)
                ? distance
                : 0;
            exitDistance -= IsInExit(range)
                ? distance
                : 0;
            end += range is StickyRange.AfterExit
                ? distance
                : 0;
        }

        return new TimelineState(state.Position, state.Limit, start, end, entryDistance, exitDistance);
    }

    private static bool IsInEntry(StickyRange range)
    {
        return range is StickyRange.DuringEntry or StickyRange.WhileCovering;
    }

    private static bool IsInExit(StickyRange range)
    {
        return range is StickyRange.DuringExit or StickyRange.WhileCovering;
    }

    // Finds out where the element is in the visible area while the box stays at its sticky place.
    private static StickyRange FindRange(double stickyPlace, double boxPlace, double visibleSize, double size, double place)
    {
        var start = stickyPlace + place - boxPlace;
        var end = start + size;
        if (start < 0 && end > visibleSize)
        {
            return StickyRange.WhileCovering;
        }

        if (start > visibleSize)
        {
            return StickyRange.BeforeEntry;
        }

        if (end > visibleSize)
        {
            return StickyRange.DuringEntry;
        }

        if (end < 0)
        {
            return StickyRange.AfterExit;
        }

        return start < 0
            ? StickyRange.DuringExit
            : StickyRange.WhileContained;
    }
}
