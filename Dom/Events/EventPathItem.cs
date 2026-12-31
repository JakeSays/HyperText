using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;

namespace HyperText.Dom.Events;

// One place that an event visits, and what the listeners there see.
internal readonly struct EventPathItem
{
    // The target whose listeners are called.
    public EventTarget Listener { get; }

    // What the listeners see as the target of the event.
    public EventTarget VisibleTarget { get; }

    // Whether the event is at its target here. This is also the case at the host of the target's
    // shadow tree.
    public bool IsAtTarget { get; }

    public EventTarget? OtherTarget { get; }

    public ImmutableArray<EventTarget> TouchTargets { get; }

    public bool IsRootOfClosedTree { get; }

    public bool IsSlotInClosedTree { get; }

    public EventPathItem(
        EventTarget listener,
        EventTarget visibleTarget,
        bool isAtTarget,
        EventTarget? otherTarget,
        ImmutableArray<EventTarget> touchTargets,
        bool isSlotInClosedTree)
    {
        Listener = listener;
        VisibleTarget = visibleTarget;
        IsAtTarget = isAtTarget;
        OtherTarget = otherTarget;
        TouchTargets = touchTargets;
        IsRootOfClosedTree = listener is ShadowRoot { Options.Mode: ShadowRootMode.Closed };
        IsSlotInClosedTree = isSlotInClosedTree;
    }

    // The path enters a closed tree at a slot and leaves it at the root. Everything deeper inside
    // than the listener is invisible for it, but trees that contain the listener are not.
    public static ImmutableArray<EventTarget> GetVisibleTargets(ImmutableArray<EventPathItem> path, EventTarget listener)
    {
        var index = 0;
        while (index < path.Length && path[index].Listener != listener)
        {
            index++;
        }

        Debug.Assert(index < path.Length, "The event is at a target that is not on its path.");
        var targets = new List<EventTarget>();
        var level = 0;
        var maximumLevel = 0;
        for (var i = index - 1; i >= 0; i--)
        {
            if (path[i].IsRootOfClosedTree)
            {
                level++;
            }

            if (level <= maximumLevel)
            {
                targets.Add(path[i].Listener);
            }

            if (path[i].IsSlotInClosedTree)
            {
                level--;
                maximumLevel = int.Min(level, maximumLevel);
            }
        }

        targets.Reverse();
        targets.Add(listener);
        level = 0;
        maximumLevel = 0;
        for (var i = index + 1; i < path.Length; i++)
        {
            if (path[i].IsSlotInClosedTree)
            {
                level++;
            }

            if (level <= maximumLevel)
            {
                targets.Add(path[i].Listener);
            }

            if (path[i].IsRootOfClosedTree)
            {
                level--;
                maximumLevel = int.Min(level, maximumLevel);
            }
        }

        return [.. targets];
    }
}
