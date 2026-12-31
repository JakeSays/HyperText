namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="Event" />.</summary>
public class EventOptions
{
    /// <summary>
    /// Whether the event also visits everything around its target on the way back up.
    /// </summary>
    public bool Bubbles { get; set; }

    /// <summary>Whether a listener can prevent the default action.</summary>
    public bool IsCancelable { get; set; }

    /// <summary>Whether the event leaves the shadow tree of its target.</summary>
    public bool IsComposed { get; set; }

    /// <summary>Creates options for an event that does not bubble and cannot be canceled.</summary>
    public EventOptions()
    {
    }
}
