// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Style.Animations.Timelines;

// Starts animations when the scroll position enters a range, as in the property "timeline-trigger".
// Other animations of the page refer to its name.
internal sealed class TimelineTrigger
{
    private const float FullPercentage = 100;

    // The smallest distance that the layout knows. Smaller ones only come from the calculations
    // here.
    private const double Tolerance = 1.0 / 64;

    public TriggerStatus Status { get; private set; }

    // Finds out whether the scroll position has entered the range or left it. The number is the
    // place of the trigger in the lists of its element.
    public void Update(ComputedStyle style, int index, TimelineState? state)
    {
        if (state is not { } timeline)
        {
            // The clock is always in the range.
            Status = TriggerStatus.Inside;
            return;
        }

        if (!timeline.IsActive)
        {
            return;
        }

        // There can be a second, larger range. The trigger only ends outside of that one.
        var motion = style.Motion;
        var start = FindPosition(motion.TimelineTriggerActivationRangeStart, index, 0, timeline);
        var end = FindPosition(motion.TimelineTriggerActivationRangeEnd, index, FullPercentage, timeline);
        var outerStart = IsAuto(motion.TimelineTriggerActiveRangeStart, index)
            ? start
            : FindPosition(motion.TimelineTriggerActiveRangeStart, index, 0, timeline);
        var outerEnd = IsAuto(motion.TimelineTriggerActiveRangeEnd, index)
            ? end
            : FindPosition(motion.TimelineTriggerActiveRangeEnd, index, FullPercentage, timeline);
        if (IsBetween(timeline.Position, start, end))
        {
            Status = TriggerStatus.Inside;
        }
        else if (Status is TriggerStatus.Inside && !IsBetween(timeline.Position, outerStart, outerEnd))
        {
            Status = TriggerStatus.Outside;
        }
    }

    private static bool IsAuto(CssValue value, int index)
    {
        return MotionValues.FindItem(value, index) is null or CssKeywordValue { Keyword: CssValueKeyword.Auto };
    }

    // The scroll position for a boundary. The start or the end of the timeline replaces the word
    // "normal".
    private static double FindPosition(CssValue value, int index, float usualPercentage, TimelineState timeline)
    {
        var progress = TimelineBoundary.Create(MotionValues.FindItem(value, index), usualPercentage) is { } boundary
            ? timeline.FindProgress(boundary)
            : usualPercentage / FullPercentage;
        return timeline.FindPosition(progress);
    }

    private static bool IsBetween(double position, double start, double end)
    {
        return position >= start - Tolerance && position <= end + Tolerance;
    }
}
