namespace HyperText.Dom.Events;

/// <summary>A form is about to be submitted.</summary>
public class SubmitEvent : Event
{
    /// <summary>The button that submits the form, or null if it was not a button.</summary>
    public Element? Submitter { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public SubmitEvent(string type, SubmitEventOptions? options = null)
        : base(type, options)
    {
        Submitter = options?.Submitter;
    }

    private protected override void SetValues(EventOptions options)
    {
        if (options is SubmitEventOptions values)
        {
            Submitter = values.Submitter;
        }
    }
}
