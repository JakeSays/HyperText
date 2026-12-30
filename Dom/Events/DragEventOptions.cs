namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="DragEvent" />.</summary>
public sealed class DragEventOptions : MouseEventOptions
{
    /// <summary>The content that is dragged, or null.</summary>
    public DataTransfer? DataTransfer { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public DragEventOptions()
    {
    }
}
