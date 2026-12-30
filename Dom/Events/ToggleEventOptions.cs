namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="ToggleEvent" />.</summary>
public sealed class ToggleEventOptions : EventOptions
{
    /// <summary>The state before the change: <c>open</c> or <c>closed</c>.</summary>
    public string OldState { get; set; } = "";

    /// <summary>The state after the change: <c>open</c> or <c>closed</c>.</summary>
    public string NewState { get; set; } = "";

    /// <summary>The element that caused the change, such as a button, or null.</summary>
    public Element? Source { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public ToggleEventOptions()
    {
    }
}
