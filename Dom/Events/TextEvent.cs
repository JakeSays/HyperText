namespace HyperText.Dom.Events;

/// <summary>
/// New text arrived. This is the old event <c>textInput</c>, which <see cref="InputEvent" /> has
/// replaced.
/// </summary>
public class TextEvent : UiEvent
{
    /// <summary>The new text.</summary>
    public string Data { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public TextEvent(string type, TextEventOptions? options = null)
        : base(type, options)
    {
        Data = options?.Data ?? "";
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is TextEventOptions values)
        {
            Data = values.Data;
        }
    }
}
