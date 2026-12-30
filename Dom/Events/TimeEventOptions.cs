namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="TimeEvent" />.</summary>
public sealed class TimeEventOptions : EventOptions
{
    /// <summary>How often the animation has been repeated.</summary>
    public int Detail { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public TimeEventOptions()
    {
    }
}
