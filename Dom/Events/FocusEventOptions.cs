namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="FocusEvent" />.</summary>
public sealed class FocusEventOptions : UiEventOptions
{
    /// <summary>The other target that loses or gets the focus, or null.</summary>
    public EventTarget? RelatedTarget { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public FocusEventOptions()
    {
    }
}
