namespace HyperText.Dom.Events;

/// <summary>A popover, a dialog or the details of an element opened or closed.</summary>
public class ToggleEvent : Event
{
    private Element? _source;

    /// <summary>The state before the change: <c>open</c> or <c>closed</c>.</summary>
    public string OldState { get; private set; } = "";

    /// <summary>The state after the change: <c>open</c> or <c>closed</c>.</summary>
    public string NewState { get; private set; } = "";

    /// <summary>
    /// The element that caused the change, such as a button, or null. A listener outside of a
    /// shadow tree sees the host in place of a node inside.
    /// </summary>
    public Element? Source => EventRetargeting.GetVisibleElement(_source, CurrentTarget);

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public ToggleEvent(string type, ToggleEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new ToggleEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        if (options is ToggleEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(ToggleEventOptions options)
    {
        OldState = options.OldState;
        NewState = options.NewState;
        _source = options.Source;
    }
}
