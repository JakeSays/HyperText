namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="SubmitEvent" />.</summary>
public sealed class SubmitEventOptions : EventOptions
{
    /// <summary>The button that submits the form, or null.</summary>
    public Element? Submitter { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public SubmitEventOptions()
    {
    }
}
