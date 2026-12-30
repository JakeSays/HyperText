namespace HyperText.Dom.Events;

/// <summary>The user drags content or drops it.</summary>
public class DragEvent : MouseEvent
{
    /// <summary>The content that is dragged, or null.</summary>
    public DataTransfer? DataTransfer { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public DragEvent(string type, DragEventOptions? options = null)
        : base(type, options)
    {
        DataTransfer = options?.DataTransfer;
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is DragEventOptions values)
        {
            DataTransfer = values.DataTransfer;
        }
    }
}
