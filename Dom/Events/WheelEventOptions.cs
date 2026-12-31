namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="WheelEvent" />.</summary>
public sealed class WheelEventOptions : MouseEventOptions
{
    /// <summary>How far to scroll horizontally.</summary>
    public double DeltaX { get; set; }

    /// <summary>How far to scroll vertically.</summary>
    public double DeltaY { get; set; }

    /// <summary>How far to scroll toward the back.</summary>
    public double DeltaZ { get; set; }

    /// <summary>The unit of the distances.</summary>
    public WheelDeltaMode DeltaMode { get; set; }

    /// <summary>
    /// Whether the wheel or the fingers have stopped, and the scrolling only continues by itself.
    /// </summary>
    public bool IsMomentum { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public WheelEventOptions()
    {
    }
}
