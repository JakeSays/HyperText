namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="TextEvent" />.</summary>
public sealed class TextEventOptions : UiEventOptions
{
    /// <summary>The new text.</summary>
    public string Data { get; set; } = "";

    /// <summary>Creates options with the default values.</summary>
    public TextEventOptions()
    {
    }
}
