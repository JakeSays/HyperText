namespace HyperText.Dom.Events;

/// <summary>The user turned the wheel of a mouse, or scrolled on a touchpad.</summary>
public class WheelEvent : MouseEvent
{
    /// <summary>How far to scroll horizontally.</summary>
    public double DeltaX { get; private set; }

    /// <summary>How far to scroll vertically.</summary>
    public double DeltaY { get; private set; }

    /// <summary>How far to scroll toward the back.</summary>
    public double DeltaZ { get; private set; }

    /// <summary>The unit of the distances.</summary>
    public WheelDeltaMode DeltaMode { get; private set; }

    /// <summary>
    /// Whether the wheel or the fingers had stopped, and the scrolling only continued by itself.
    /// </summary>
    public bool IsMomentum { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public WheelEvent(string type, WheelEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new WheelEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is WheelEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(WheelEventOptions options)
    {
        DeltaX = options.DeltaX;
        DeltaY = options.DeltaY;
        DeltaZ = options.DeltaZ;
        DeltaMode = options.DeltaMode;
        IsMomentum = options.IsMomentum;
    }
}
