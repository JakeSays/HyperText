namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="CompositionEvent" />.</summary>
public sealed class CompositionEventOptions : UiEventOptions
{
    /// <summary>The text that the input method has composed so far.</summary>
    public string Data { get; set; } = "";

    /// <summary>Creates options with the default values.</summary>
    public CompositionEventOptions()
    {
    }
}
