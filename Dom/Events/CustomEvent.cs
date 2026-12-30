namespace HyperText.Dom.Events;

/// <summary>An event that the host defines, together with its data.</summary>
public class CustomEvent : Event
{
    /// <summary>The data of the caller, or null.</summary>
    public object? Detail { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public CustomEvent(string type, CustomEventOptions? options = null)
        : base(type, options)
    {
        Detail = options?.Detail;
    }

    private protected override void SetValues(EventOptions options)
    {
        if (options is CustomEventOptions custom)
        {
            Detail = custom.Detail;
        }
    }
}
