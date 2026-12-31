namespace HyperText.Dom.Events;

/// <summary>The gradual change of a style property started or ended.</summary>
public class TransitionEvent : Event
{
    /// <summary>The name of the style property.</summary>
    public string PropertyName { get; private set; } = "";

    /// <summary>How long the transition has been running, in seconds.</summary>
    public double ElapsedTime { get; private set; }

    /// <summary>
    /// The pseudo-element that changes, such as <c>::before</c>, or an empty string.
    /// </summary>
    public string PseudoElement { get; private set; } = "";

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public TransitionEvent(string type, TransitionEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new TransitionEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        if (options is TransitionEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(TransitionEventOptions options)
    {
        PropertyName = options.PropertyName;
        ElapsedTime = options.ElapsedTime;
        PseudoElement = options.PseudoElement;
    }
}
