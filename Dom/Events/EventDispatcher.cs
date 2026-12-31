using System.Collections.Immutable;
using HyperText.Dom.CustomElements;

namespace HyperText.Dom.Events;

// Sends an event along its path: down to the target, and back up if it bubbles.
internal static class EventDispatcher
{
    // The result is false if a listener prevented the default action.
    public static bool Dispatch(Event dispatchedEvent, EventTarget target)
    {
        // Only a node has a document that can report errors. For other targets, the caller gets the
        // first one.
        var errors = new ErrorCollector((target as Node)?.Document.Microtasks.ErrorHandler);
        var builder = new EventPathBuilder(dispatchedEvent, target);
        var path = builder.Build();
        var isInShadowTree = IsInShadowTree(path);
        var activationTarget = builder.ActivationTarget;
        dispatchedEvent.BeginDispatch(path);
        try
        {
            activationTarget?.PrepareActivation();
            for (var i = path.Length; i >= 1; i--)
            {
                var phase = path[i - 1].IsAtTarget
                    ? EventPhase.AtTarget
                    : EventPhase.Capturing;
                CallListeners(dispatchedEvent, path[i - 1], phase, true, ref errors);
            }

            foreach (var item in path)
            {
                if (item.IsAtTarget || dispatchedEvent.Bubbles)
                {
                    var phase = item.IsAtTarget
                        ? EventPhase.AtTarget
                        : EventPhase.Bubbling;
                    CallListeners(dispatchedEvent, item, phase, false, ref errors);
                }
            }
        }
        finally
        {
            dispatchedEvent.EndDispatch();
        }

        // Code that keeps the event must not find the inside of a shadow tree in it.
        if (isInShadowTree)
        {
            dispatchedEvent.Target = null;
            dispatchedEvent.OtherTarget = null;
            dispatchedEvent.SetTouchTargets([]);
        }

        if (dispatchedEvent.IsDefaultPrevented)
        {
            activationTarget?.CancelActivation();
        }
        else
        {
            dispatchedEvent.OriginalTarget = target;
            activationTarget?.Activate(dispatchedEvent);
            dispatchedEvent.OriginalTarget = null;
        }

        errors.ThrowFirst();
        return !dispatchedEvent.IsDefaultPrevented;
    }

    // Whether the outermost listeners still see something that is inside of a shadow tree.
    private static bool IsInShadowTree(ImmutableArray<EventPathItem> path)
    {
        for (var i = path.Length; i >= 1; i--)
        {
            var item = path[i - 1];
            if (!item.IsAtTarget)
            {
                continue;
            }

            if (IsInShadowTree(item.VisibleTarget) || IsInShadowTree(item.OtherTarget))
            {
                return true;
            }

            foreach (var target in item.TouchTargets)
            {
                if (IsInShadowTree(target))
                {
                    return true;
                }
            }

            return false;
        }

        return false;
    }

    private static bool IsInShadowTree(EventTarget? target)
    {
        return target is Node node && node.GetRoot() is ShadowRoot;
    }

    private static void CallListeners(Event dispatchedEvent, EventPathItem item, EventPhase phase, bool isCapture, ref ErrorCollector errors)
    {
        dispatchedEvent.Phase = phase;
        dispatchedEvent.Target = item.VisibleTarget;
        dispatchedEvent.OtherTarget = item.OtherTarget;
        if (!item.TouchTargets.IsEmpty)
        {
            dispatchedEvent.SetTouchTargets(item.TouchTargets);
        }

        if (dispatchedEvent.IsPropagationStopped)
        {
            return;
        }

        dispatchedEvent.CurrentTarget = item.Listener;
        if (item.Listener.Listeners is not { } listeners)
        {
            return;
        }

        // All listeners of the event see the list as it is now.
        var entries = listeners.Entries;
        var isFound = CallListeners(dispatchedEvent, listeners, entries, isCapture, ref errors);
        if (!isFound && dispatchedEvent.IsTrusted && GetLegacyType(dispatchedEvent.Type) is { } legacyType)
        {
            var type = dispatchedEvent.Type;
            dispatchedEvent.Type = legacyType;
            CallListeners(dispatchedEvent, listeners, entries, isCapture, ref errors);
            dispatchedEvent.Type = type;
        }
    }

    // The result is true if there is any listener for the type, even if it is for the other
    // direction.
    private static bool CallListeners(
        Event dispatchedEvent,
        EventListenerList list,
        ImmutableArray<RegisteredListener> entries,
        bool isCapture,
        ref ErrorCollector errors)
    {
        var isFound = false;
        foreach (var listener in entries)
        {
            if (listener.IsRemoved || listener.Type != dispatchedEvent.Type)
            {
                continue;
            }

            isFound = true;
            if (listener.IsCapture != isCapture)
            {
                continue;
            }

            if (listener.IsOnce)
            {
                list.Remove(listener);
            }

            dispatchedEvent.IsInPassiveListener = listener.IsPassive;
            var call = () => listener.Callback(dispatchedEvent);
            errors.Run(() => CustomElementReactions.Current.RunSeparately(call));
            dispatchedEvent.IsInPassiveListener = false;
            if (dispatchedEvent.IsImmediatePropagationStopped)
            {
                break;
            }
        }

        return isFound;
    }

    // The types from before these events became a standard. They only count where nobody listens to
    // the new name.
    private static string? GetLegacyType(string type)
    {
        return type switch
        {
            "animationend" => "webkitAnimationEnd",
            "animationiteration" => "webkitAnimationIteration",
            "animationstart" => "webkitAnimationStart",
            "transitionend" => "webkitTransitionEnd",
            _ => null,
        };
    }
}
