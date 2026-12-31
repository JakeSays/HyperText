namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="AnimationEvent" />.</summary>
public sealed class AnimationEventOptions : EventOptions
{
    /// <summary>The name of the animation in the style sheet.</summary>
    public string AnimationName { get; set; } = "";

    /// <summary>How long the animation has been running, in seconds.</summary>
    public double ElapsedTime { get; set; }

    /// <summary>
    /// The pseudo-element that is animated, such as <c>::before</c>, or an empty string.
    /// </summary>
    public string PseudoElement { get; set; } = "";

    /// <summary>Creates options with the default values.</summary>
    public AnimationEventOptions()
    {
    }
}
