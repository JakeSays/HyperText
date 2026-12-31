namespace HyperText.Dom.Events;

/// <summary>The user copies, cuts or pastes.</summary>
public class ClipboardEvent : Event
{
    /// <summary>
    /// The content of the clipboard, or null. A listener of <c>copy</c> or <c>cut</c> that prevents
    /// the default action can fill it with other content.
    /// </summary>
    public DataTransfer? ClipboardData { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public ClipboardEvent(string type, ClipboardEventOptions? options = null)
        : base(type, options)
    {
        ClipboardData = options?.ClipboardData;
    }

    private protected override void SetValues(EventOptions options)
    {
        if (options is ClipboardEventOptions values)
        {
            ClipboardData = values.ClipboardData;
        }
    }
}
