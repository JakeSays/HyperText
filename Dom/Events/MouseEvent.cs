namespace HyperText.Dom.Events;

/// <summary>An event of the mouse or another pointer.</summary>
public class MouseEvent : InputDeviceEvent
{
    /// <summary>The horizontal place on the screen.</summary>
    public double ScreenX { get; private set; }

    /// <summary>The vertical place on the screen.</summary>
    public double ScreenY { get; private set; }

    /// <summary>The horizontal place in the visible part of the document.</summary>
    public double ClientX { get; private set; }

    /// <summary>The vertical place in the visible part of the document.</summary>
    public double ClientY { get; private set; }

    /// <summary>The horizontal distance to the place of the last event.</summary>
    public double MovementX { get; private set; }

    /// <summary>The vertical distance to the place of the last event.</summary>
    public double MovementY { get; private set; }

    /// <summary>
    /// The horizontal distance from the edge of the target. Only the control knows it, so it is 0 for an event that code
    /// created.
    /// </summary>
    public double OffsetX { get; internal set; }

    /// <summary>
    /// The vertical distance from the edge of the target. Only the control knows it, so it is 0 for an event that code
    /// created.
    /// </summary>
    public double OffsetY { get; internal set; }

    /// <summary>The button that the event is about.</summary>
    public EventButton Button { get; private set; }

    /// <summary>All buttons that were pressed.</summary>
    public EventButtons Buttons { get; private set; }

    /// <summary>The other target that the pointer left or entered, or null.</summary>
    public EventTarget? RelatedTarget => OtherTarget;

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public MouseEvent(string type, MouseEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new MouseEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is MouseEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(MouseEventOptions options)
    {
        ScreenX = options.ScreenX;
        ScreenY = options.ScreenY;
        ClientX = options.ClientX;
        ClientY = options.ClientY;
        MovementX = options.MovementX;
        MovementY = options.MovementY;
        Button = options.Button;
        Buttons = options.Buttons;
        OtherTarget = options.RelatedTarget;
    }
}
