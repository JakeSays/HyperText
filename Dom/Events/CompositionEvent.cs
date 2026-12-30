namespace HyperText.Dom.Events;

/// <summary>An input method composes a text, for example for Chinese or for accents.</summary>
public class CompositionEvent : UiEvent
{
    /// <summary>The text that the input method has composed so far.</summary>
    public string Data { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public CompositionEvent(string type, CompositionEventOptions? options = null)
        : base(type, options)
    {
        Data = options?.Data ?? "";
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is CompositionEventOptions values)
        {
            Data = values.Data;
        }
    }
}
