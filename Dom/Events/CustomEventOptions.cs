namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="CustomEvent" />.</summary>
public sealed class CustomEventOptions : EventOptions
{
    /// <summary>Any data of the caller.</summary>
    public object? Detail { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public CustomEventOptions()
    {
    }
}
