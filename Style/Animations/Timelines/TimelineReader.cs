using System;
using System.Collections.Generic;

namespace HyperText.Style.Animations.Timelines;

// The states of all timelines after a layout. Several animations can follow the same one.
internal sealed class TimelineReader
{
    private readonly TimelineFinder _finder = new();
    private readonly Dictionary<ScrollTimeline, TimelineState> _states = [];

    // Finds the state of a timeline that exists. The layout supplies this function.
    private readonly Func<ScrollTimeline, TimelineState> _measure;

    public TimelineReader(Func<ScrollTimeline, TimelineState> measure)
    {
        _measure = measure;
    }

    public TimelineState Read(StyleTarget target, TimelineReference reference)
    {
        var timeline = _finder.Find(target, reference);
        if (!_states.TryGetValue(timeline, out var state))
        {
            state = timeline.Kind switch
            {
                TimelineKind.Missing => TimelineState.Missing,
                TimelineKind.Unresolved => default,
                TimelineKind.Nearest or TimelineKind.Root or TimelineKind.Self or TimelineKind.View => _measure(timeline),
                _ => throw new ArgumentException("The kind of the timeline is not defined.", nameof(reference)),
            };
            _states.Add(timeline, state);
        }

        return state;
    }
}
