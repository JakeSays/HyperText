namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="InputDeviceEvent" />.</summary>
public abstract class InputDeviceEventOptions : UiEventOptions
{
    /// <summary>The modifier keys that are pressed or locked.</summary>
    public EventModifiers Modifiers { get; set; }

    private protected InputDeviceEventOptions()
    {
    }
}
