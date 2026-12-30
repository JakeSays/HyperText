namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="ClipboardEvent" />.</summary>
public sealed class ClipboardEventOptions : EventOptions
{
    /// <summary>The content of the clipboard, or null.</summary>
    public DataTransfer? ClipboardData { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public ClipboardEventOptions()
    {
    }
}
