namespace HyperText.Dom.Events;

/// <summary>An animation of a style sheet started, ended or repeated.</summary>
public class AnimationEvent : Event
{
    /// <summary>The name of the animation in the style sheet.</summary>
    public string AnimationName { get; private set; } = "";

    /// <summary>How long the animation has been running, in seconds.</summary>
    public double ElapsedTime { get; private set; }

    /// <summary>
    /// The pseudo-element that is animated, such as <c>::before</c>, or an empty string.
    /// </summary>
    public string PseudoElement { get; private set; } = "";

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public AnimationEvent(string type, AnimationEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new AnimationEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        if (options is AnimationEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(AnimationEventOptions options)
    {
        AnimationName = options.AnimationName;
        ElapsedTime = options.ElapsedTime;
        PseudoElement = options.PseudoElement;
    }
}
