using System;
using System.Collections.Immutable;
using System.Diagnostics;

namespace HyperText.Dom.Events;

/// <summary>
/// Something that happened, and that the listeners of an <see cref="EventTarget" /> learn about.
/// </summary>
public class Event
{
    private static readonly long StartTime = Stopwatch.GetTimestamp();

    /// <summary>The type, such as <c>click</c>.</summary>
    public string Type { get; internal set; }

    /// <summary>
    /// Where the event happened, or null before the first dispatch. A listener outside of a shadow
    /// tree sees the host of the tree in place of a node inside.
    /// </summary>
    public EventTarget? Target { get; internal set; }

    /// <summary>
    /// The target whose listeners are being called, or null outside of a listener.
    /// </summary>
    public EventTarget? CurrentTarget { get; internal set; }

    /// <summary>Where the event is on its way.</summary>
    public EventPhase Phase { get; internal set; }

    /// <summary>
    /// Whether the event also visits everything around its target on the way back up.
    /// </summary>
    public bool Bubbles { get; private set; }

    /// <summary>Whether a listener can prevent the default action.</summary>
    public bool IsCancelable { get; private set; }

    /// <summary>Whether the event leaves the shadow tree of its target.</summary>
    public bool IsComposed { get; private set; }

    /// <summary>Whether a listener called <see cref="PreventDefault" />.</summary>
    public bool IsDefaultPrevented { get; private set; }

    /// <summary>Whether a listener called <see cref="StopPropagation" />.</summary>
    public bool IsPropagationStopped { get; private set; }

    /// <summary>
    /// Whether the user or the control caused the event, and not code that dispatched it.
    /// </summary>
    public bool IsTrusted { get; internal set; }

    /// <summary>
    /// When the event was created, as the time since this library was first used.
    /// </summary>
    public TimeSpan TimeStamp { get; } = Stopwatch.GetElapsedTime(StartTime);

    // Whether the event has a type. Only an event from Document.CreateEvent can lack one.
    internal bool IsInitialized { get; set; } = true;

    internal bool IsDispatching { get; private set; }

    internal bool IsImmediatePropagationStopped { get; private set; }

    internal bool IsInPassiveListener { get; set; }

    // The other node that some events have, such as the one that the pointer came from. For most
    // events, it is null.
    internal EventTarget? OtherTarget { get; set; }

    // The target that the event was dispatched to, even inside of a shadow tree. Default actions
    // need it.
    internal EventTarget? OriginalTarget { get; set; }

    // Every place that the event visits, or empty outside of a dispatch.
    internal ImmutableArray<EventPathItem> Path { get; private set; } = [];

    // The targets of the fingers of a touch event.
    internal virtual ImmutableArray<EventTarget> TouchTargets => [];

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type, such as <c>click</c>.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public Event(string type, EventOptions? options = null)
    {
        Type = type;
        SetFlags(options ?? new EventOptions());
    }

    /// <summary>
    /// Changes the type and the other properties, so that the event can be used for something else.
    /// During a dispatch, nothing happens.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="options">
    /// The other properties. Those that the options do not include stay as they are, for example
    /// the buttons of a mouse event if this is a plain <see cref="EventOptions" />.
    /// </param>
    public void Initialize(string type, EventOptions? options = null)
    {
        if (IsDispatching)
        {
            return;
        }

        options ??= new EventOptions();
        Type = type;
        Target = null;
        IsInitialized = true;
        IsTrusted = false;
        IsDefaultPrevented = false;
        ClearPropagationFlags();
        SetFlags(options);
        SetValues(options);
    }

    /// <summary>
    /// Lists all targets that the event visits and that the current listener may know about.
    /// </summary>
    /// <returns>
    /// The targets from the innermost to the outermost one. The inside of a closed shadow tree is
    /// left out for listeners outside of it. Outside of a dispatch, the result is empty.
    /// </returns>
    public ImmutableArray<EventTarget> GetComposedPath()
    {
        return CurrentTarget is null
            ? []
            : EventPathItem.GetVisibleTargets(Path, CurrentTarget);
    }

    /// <summary>Stops the event after the listeners of the current target.</summary>
    public void StopPropagation()
    {
        IsPropagationStopped = true;
    }

    /// <summary>Stops the event after the current listener.</summary>
    public void StopImmediatePropagation()
    {
        IsPropagationStopped = true;
        IsImmediatePropagationStopped = true;
    }

    /// <summary>
    /// Prevents what usually happens after the event, such as following a link. For an event that
    /// is not cancelable, and in a passive listener, nothing happens.
    /// </summary>
    public void PreventDefault()
    {
        if (IsCancelable && !IsInPassiveListener)
        {
            IsDefaultPrevented = true;
        }
    }

    internal void BeginDispatch(ImmutableArray<EventPathItem> path)
    {
        IsDispatching = true;
        Path = path;
    }

    internal void EndDispatch()
    {
        IsDispatching = false;
        Path = [];
        Phase = EventPhase.None;
        CurrentTarget = null;
        ClearPropagationFlags();
    }

    // The targets as the listeners at one place of the path see them.
    internal virtual void SetTouchTargets(ImmutableArray<EventTarget> targets)
    {
    }

    // Copies the options that belong to the class of the event. Each constructor does this for its
    // own class.
    private protected virtual void SetValues(EventOptions options)
    {
    }

    private void SetFlags(EventOptions options)
    {
        Bubbles = options.Bubbles;
        IsCancelable = options.IsCancelable;
        IsComposed = options.IsComposed;
    }

    private void ClearPropagationFlags()
    {
        IsPropagationStopped = false;
        IsImmediatePropagationStopped = false;
    }
}
