namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="MouseEvent" />.</summary>
public class MouseEventOptions : InputDeviceEventOptions
{
    /// <summary>The horizontal place on the screen.</summary>
    public double ScreenX { get; set; }

    /// <summary>The vertical place on the screen.</summary>
    public double ScreenY { get; set; }

    /// <summary>The horizontal place in the visible part of the document.</summary>
    public double ClientX { get; set; }

    /// <summary>The vertical place in the visible part of the document.</summary>
    public double ClientY { get; set; }

    /// <summary>The horizontal distance to the place of the last event.</summary>
    public double MovementX { get; set; }

    /// <summary>The vertical distance to the place of the last event.</summary>
    public double MovementY { get; set; }

    /// <summary>The button that the event is about.</summary>
    public EventButton Button { get; set; }

    /// <summary>All buttons that are pressed.</summary>
    public EventButtons Buttons { get; set; }

    /// <summary>The other target that the pointer leaves or enters, or null.</summary>
    public EventTarget? RelatedTarget { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public MouseEventOptions()
    {
    }
}
