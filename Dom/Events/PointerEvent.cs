using System.Collections.Immutable;

namespace HyperText.Dom.Events;

/// <summary>An event of a mouse, a pen or a finger.</summary>
public class PointerEvent : MouseEvent
{
    /// <summary>
    /// The number of the pointer, which stays the same while the pointer is active.
    /// </summary>
    public int PointerId { get; private set; }

    /// <summary>The width of the contact area.</summary>
    public double Width { get; private set; }

    /// <summary>The height of the contact area.</summary>
    public double Height { get; private set; }

    /// <summary>The pressure from 0 to 1.</summary>
    public double Pressure { get; private set; }

    /// <summary>The pressure of the barrel of a pen from -1 to 1.</summary>
    public double TangentialPressure { get; private set; }

    /// <summary>The angle in degrees to the left or right, from -90 to 90.</summary>
    public int TiltX { get; private set; }

    /// <summary>The angle in degrees toward the user or away, from -90 to 90.</summary>
    public int TiltY { get; private set; }

    /// <summary>The rotation of a pen around its own axis in degrees, from 0 to 359.</summary>
    public int Twist { get; private set; }

    /// <summary>The angle between the pen and the screen in radians.</summary>
    public double AltitudeAngle { get; private set; }

    /// <summary>The direction of the pen seen from above in radians.</summary>
    public double AzimuthAngle { get; private set; }

    /// <summary>
    /// The kind of pointer: <c>mouse</c>, <c>pen</c>, <c>touch</c>, or an empty string if it is
    /// unknown.
    /// </summary>
    public string PointerType { get; private set; } = "";

    /// <summary>Whether this is the first of several pointers of the same kind.</summary>
    public bool IsPrimary { get; private set; }

    /// <summary>The number of the device, or 0 if it is unknown.</summary>
    public int PersistentDeviceId { get; private set; }

    /// <summary>The single movements that this event stands for.</summary>
    public ImmutableArray<PointerEvent> CoalescedEvents { get; private set; }

    /// <summary>Movements that will probably follow.</summary>
    public ImmutableArray<PointerEvent> PredictedEvents { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public PointerEvent(string type, PointerEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new PointerEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is PointerEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(PointerEventOptions options)
    {
        PointerId = options.PointerId;
        Width = options.Width;
        Height = options.Height;
        Pressure = options.Pressure;
        TangentialPressure = options.TangentialPressure;
        Twist = options.Twist;
        PointerType = options.PointerType;
        IsPrimary = options.IsPrimary;
        PersistentDeviceId = options.PersistentDeviceId;
        CoalescedEvents = options.CoalescedEvents;
        PredictedEvents = options.PredictedEvents;

        var direction = new PenDirection(options.TiltX, options.TiltY, options.AltitudeAngle, options.AzimuthAngle);
        TiltX = direction.TiltX;
        TiltY = direction.TiltY;
        AltitudeAngle = direction.AltitudeAngle;
        AzimuthAngle = direction.AzimuthAngle;
    }
}
