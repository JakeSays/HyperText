using System;
using System.Runtime.CompilerServices;

namespace HyperText.Dom.Events;

/// <summary>
/// Something that events happen to, and that has listeners for them. Every node is one.
/// </summary>
public class EventTarget
{
    // Very few targets have listeners, so this is not a field. Elements have a better place for
    // them.
    private static readonly ConditionalWeakTable<EventTarget, EventListenerList> ListenerLists = [];

    // Null as long as nobody has added a listener.
    internal virtual EventListenerList? Listeners
    {
        get => ListenerLists.TryGetValue(this, out var listeners)
            ? listeners
            : null;
        set => ListenerLists.AddOrUpdate(this, value!);
    }

    // Whether a click does something here, such as following a link. The three methods below
    // describe what.
    internal virtual bool HasActivationBehavior => false;

    /// <summary>Creates a target that is not a node.</summary>
    public EventTarget()
    {
    }

    /// <summary>Adds a listener. If the same one is there already, nothing happens.</summary>
    /// <param name="type">
    /// The type of the events, such as <c>click</c>. Upper and lower case are different.
    /// </param>
    /// <param name="listener">What to call for each event.</param>
    /// <param name="options">When to call the listener, or null for the usual behavior.</param>
    public void AddEventListener(string type, Action<Event> listener, EventListenerOptions? options = null)
    {
        options ??= new EventListenerOptions();
        if (options.CancellationToken.IsCancellationRequested)
        {
            return;
        }

        var isPassive = options.IsPassive ?? IsPassiveByDefault(type);
        var entry = new RegisteredListener(type, listener, options.IsCapture, options.IsOnce, isPassive);
        Listeners ??= new EventListenerList();
        if (Listeners.Add(entry))
        {
            entry.FollowToken(options.CancellationToken, Listeners);
        }
    }

    /// <summary>Removes a listener. If it is not there, nothing happens.</summary>
    /// <param name="type">The type of the events.</param>
    /// <param name="listener">The same delegate as for <see cref="AddEventListener" />.</param>
    /// <param name="isCapture">
    /// Whether the listener was added for the way down to the target.
    /// </param>
    public void RemoveEventListener(string type, Action<Event> listener, bool isCapture = false)
    {
        Listeners?.Remove(type, listener, isCapture);
    }

    /// <summary>Calls the listeners of this target and of everything around it.</summary>
    /// <param name="dispatchedEvent">The event. The same one can be dispatched again later.</param>
    /// <returns>False if a listener prevented the default action.</returns>
    /// <exception cref="DomException">
    /// The event is being dispatched already, or it still needs a type.
    /// </exception>
    public bool DispatchEvent(Event dispatchedEvent)
    {
        if (dispatchedEvent.IsDispatching || !dispatchedEvent.IsInitialized)
        {
            throw new DomException(DomErrorKind.InvalidState, "The event is being dispatched already, or it still needs a type.");
        }

        dispatchedEvent.IsTrusted = false;
        return EventDispatcher.Dispatch(dispatchedEvent, this);
    }

    // For events that the user or the control causes, and not the code of a host.
    internal bool DispatchTrustedEvent(Event dispatchedEvent)
    {
        dispatchedEvent.IsTrusted = true;
        return EventDispatcher.Dispatch(dispatchedEvent, this);
    }

    // The target that an event visits after this one, if this is not a node.
    internal virtual EventTarget? GetEventParent(Event dispatchedEvent)
    {
        return null;
    }

    // Runs before the listeners. A checkbox changes its state here, so that listeners see the new
    // one.
    internal virtual void PrepareActivation()
    {
    }

    // Reverses the preparation, because a listener prevented the default action.
    internal virtual void CancelActivation()
    {
    }

    internal virtual void Activate(Event activatingEvent)
    {
    }

    // Listeners for scrolling usually do not prevent it. On a whole page, only an explicit option
    // can say that one does.
    private bool IsPassiveByDefault(string type)
    {
        return type is "touchstart" or "touchmove" or "wheel" or "mousewheel"
            && this is Node node
            && (node == node.Document || node == node.Document.DocumentElement || node == node.Document.Body);
    }
}
