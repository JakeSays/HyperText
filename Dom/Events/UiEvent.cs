namespace HyperText.Dom.Events;

/// <summary>An event that comes from the user interface.</summary>
public class UiEvent : Event
{
    /// <summary>
    /// A number whose meaning depends on the type. For a click, it counts the clicks at the same
    /// place.
    /// </summary>
    public int Detail { get; private set; }

    /// <summary>The number of the key or button, for old code.</summary>
    public int Which { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public UiEvent(string type, UiEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new UiEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is UiEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(UiEventOptions options)
    {
        Detail = options.Detail;
        Which = options.Which;
    }
}
