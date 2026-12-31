// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;

namespace HyperText.Layout.Gaps;

// A place where a gap meets one in the other direction, or the edge of the content. A rule in the
// gap can end there.
internal readonly struct GapCrossing
{
    public LayoutUnit Offset { get; }

    // The size of the gap that crosses here. It is zero at the edge of the content.
    public LayoutUnit Size { get; }

    // What a percentage for the distance between the rule and this place relates to: the size of
    // the gap or of the whole window
    public LayoutUnit PercentageBase { get; }

    public GapWindow Window { get; }

    // What is beside the gap from here to the next crossing
    public GapState State { get; }

    public bool IsEdge { get; }

    // The number of the gap that crosses here. It is null if this can be two different ones.
    public int? CrossingGap { get; }

    private GapCrossing(LayoutUnit offset, LayoutUnit size, LayoutUnit percentageBase, GapWindow window, GapState state, bool isEdge, int? crossingGap)
    {
        Offset = offset;
        Size = size;
        PercentageBase = percentageBase;
        Window = window;
        State = state;
        IsEdge = isEdge;
        CrossingGap = crossingGap;
    }

    public static GapCrossing CreateEdge(LayoutUnit offset, GapState state = GapState.None)
    {
        return new GapCrossing(offset, LayoutUnit.Zero, LayoutUnit.Zero, GapWindow.None, state, true, null);
    }

    public static GapCrossing Create(LayoutUnit offset, LayoutUnit size, int? crossingGap, GapState state = GapState.None)
    {
        return new GapCrossing(offset, size, size, GapWindow.None, state, false, crossingGap);
    }

    public static GapCrossing CreateWindow(LayoutUnit offset, LayoutUnit size, GapWindow window, LayoutUnit windowSize)
    {
        return new GapCrossing(offset, size, windowSize, window, GapState.None, false, null);
    }
}
