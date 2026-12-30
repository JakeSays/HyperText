namespace HyperText.Dom.Events;

/// <summary>The unit of the distances of a <see cref="WheelEvent" />.</summary>
public enum WheelDeltaMode
{
    /// <summary>Pixels.</summary>
    Pixel = 0,

    /// <summary>Lines of text.</summary>
    Line = 1,

    /// <summary>Pages.</summary>
    Page = 2,
}
