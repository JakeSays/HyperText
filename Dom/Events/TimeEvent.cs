namespace HyperText.Dom.Events;

/// <summary>An animation of SVG started, ended or began again.</summary>
public class TimeEvent : Event
{
    /// <summary>How often the animation has been repeated.</summary>
    public int Detail { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public TimeEvent(string type, TimeEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new TimeEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        if (options is TimeEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(TimeEventOptions options)
    {
        Detail = options.Detail;
    }
}
