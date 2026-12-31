using System.Collections.Immutable;

namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="PointerEvent" />.</summary>
public sealed class PointerEventOptions : MouseEventOptions
{
    /// <summary>
    /// The number of the pointer, which stays the same while the pointer is active.
    /// </summary>
    public int PointerId { get; set; }

    /// <summary>The width of the contact area.</summary>
    public double Width { get; set; } = 1;

    /// <summary>The height of the contact area.</summary>
    public double Height { get; set; } = 1;

    /// <summary>The pressure from 0 to 1.</summary>
    public double Pressure { get; set; }

    /// <summary>The pressure of the barrel of a pen from -1 to 1.</summary>
    public double TangentialPressure { get; set; }

    /// <summary>
    /// The angle in degrees to the left or right, from -90 to 90. If this is null, it is computed
    /// from the altitude and the azimuth.
    /// </summary>
    public int? TiltX { get; set; }

    /// <summary>
    /// The angle in degrees toward the user or away, from -90 to 90. If this is null, it is
    /// computed from the altitude and the azimuth.
    /// </summary>
    public int? TiltY { get; set; }

    /// <summary>The rotation of a pen around its own axis in degrees, from 0 to 359.</summary>
    public int Twist { get; set; }

    /// <summary>
    /// The angle between the pen and the screen in radians. If this is null, it is computed from
    /// the two tilt angles.
    /// </summary>
    public double? AltitudeAngle { get; set; }

    /// <summary>
    /// The direction of the pen seen from above in radians. If this is null, it is computed from
    /// the two tilt angles.
    /// </summary>
    public double? AzimuthAngle { get; set; }

    /// <summary>
    /// The kind of pointer: <c>mouse</c>, <c>pen</c>, <c>touch</c>, or an empty string if it is
    /// unknown.
    /// </summary>
    public string PointerType { get; set; } = "";

    /// <summary>Whether this is the first of several pointers of the same kind.</summary>
    public bool IsPrimary { get; set; }

    /// <summary>The number of the device, or 0 if it is unknown.</summary>
    public int PersistentDeviceId { get; set; }

    /// <summary>The single movements that this event stands for.</summary>
    public ImmutableArray<PointerEvent> CoalescedEvents { get; set; } = [];

    /// <summary>Movements that will probably follow.</summary>
    public ImmutableArray<PointerEvent> PredictedEvents { get; set; } = [];

    /// <summary>Creates options with the default values.</summary>
    public PointerEventOptions()
    {
    }
}
