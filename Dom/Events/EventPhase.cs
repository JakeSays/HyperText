namespace HyperText.Dom.Events;

/// <summary>Where an event is on its way through the tree.</summary>
public enum EventPhase
{
    /// <summary>The event is not being dispatched.</summary>
    None = 0,

    /// <summary>The event is on the way down to its target.</summary>
    Capturing = 1,

    /// <summary>
    /// The event is at its target, or at the host of the shadow tree that contains the target.
    /// </summary>
    AtTarget = 2,

    /// <summary>The event is on the way back up.</summary>
    Bubbling = 3,
}
