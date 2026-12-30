using System.Collections.Immutable;

namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="TouchEvent" />.</summary>
public sealed class TouchEventOptions : InputDeviceEventOptions
{
    /// <summary>All fingers on the screen.</summary>
    public ImmutableArray<Touch> Touches { get; set; } = [];

    /// <summary>The fingers that started at the target of the event.</summary>
    public ImmutableArray<Touch> TargetTouches { get; set; } = [];

    /// <summary>The fingers that the event is about.</summary>
    public ImmutableArray<Touch> ChangedTouches { get; set; } = [];

    /// <summary>Creates options with the default values.</summary>
    public TouchEventOptions()
    {
    }
}
