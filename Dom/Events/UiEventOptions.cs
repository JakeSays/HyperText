namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="UiEvent" />.</summary>
public class UiEventOptions : EventOptions
{
    /// <summary>
    /// A number whose meaning depends on the type. For a click, it counts the clicks at the same
    /// place.
    /// </summary>
    public int Detail { get; set; }

    /// <summary>The number of the key or button, for old code.</summary>
    public int Which { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public UiEventOptions()
    {
    }
}
