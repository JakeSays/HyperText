namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="TransitionEvent" />.</summary>
public sealed class TransitionEventOptions : EventOptions
{
    /// <summary>The name of the style property.</summary>
    public string PropertyName { get; set; } = "";

    /// <summary>How long the transition has been running, in seconds.</summary>
    public double ElapsedTime { get; set; }

    /// <summary>
    /// The pseudo-element that changes, such as <c>::before</c>, or an empty string.
    /// </summary>
    public string PseudoElement { get; set; } = "";

    /// <summary>Creates options with the default values.</summary>
    public TransitionEventOptions()
    {
    }
}
