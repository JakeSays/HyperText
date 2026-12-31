namespace HyperText.Dom.Events;

/// <summary>One finger or pen on the screen, as a part of a <see cref="TouchEvent" />.</summary>
public sealed class Touch
{
    /// <summary>
    /// The number of the finger, which does not change while the finger touches the screen.
    /// </summary>
    public int Identifier { get; }

    /// <summary>
    /// Where the finger touched the screen first. A listener outside of a shadow tree sees the host
    /// in place of a node inside.
    /// </summary>
    public EventTarget Target { get; }

    /// <summary>The horizontal place on the screen.</summary>
    public double ScreenX { get; }

    /// <summary>The vertical place on the screen.</summary>
    public double ScreenY { get; }

    /// <summary>The horizontal place in the visible part of the document.</summary>
    public double ClientX { get; }

    /// <summary>The vertical place in the visible part of the document.</summary>
    public double ClientY { get; }

    /// <summary>The horizontal place in the whole document.</summary>
    public double PageX { get; }

    /// <summary>The vertical place in the whole document.</summary>
    public double PageY { get; }

    /// <summary>The first radius of the ellipse that describes the contact area.</summary>
    public double RadiusX { get; }

    /// <summary>The second radius of the ellipse that describes the contact area.</summary>
    public double RadiusY { get; }

    /// <summary>The rotation of the ellipse in degrees.</summary>
    public double RotationAngle { get; }

    /// <summary>The pressure from 0 to 1.</summary>
    public double Force { get; }

    /// <summary>The angle between a pen and the screen in radians.</summary>
    public double AltitudeAngle { get; }

    /// <summary>The direction of a pen seen from above in radians.</summary>
    public double AzimuthAngle { get; }

    /// <summary>What touches the screen.</summary>
    public TouchKind Kind { get; }

    /// <summary>Creates the description of a finger.</summary>
    /// <param name="identifier">The number of the finger.</param>
    /// <param name="target">Where the finger touched the screen first.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public Touch(int identifier, EventTarget target, TouchOptions? options = null)
    {
        options ??= new TouchOptions();
        Identifier = identifier;
        Target = target;
        ScreenX = options.ScreenX;
        ScreenY = options.ScreenY;
        ClientX = options.ClientX;
        ClientY = options.ClientY;
        PageX = options.PageX;
        PageY = options.PageY;
        RadiusX = options.RadiusX;
        RadiusY = options.RadiusY;
        RotationAngle = options.RotationAngle;
        Force = options.Force;
        AltitudeAngle = options.AltitudeAngle;
        AzimuthAngle = options.AzimuthAngle;
        Kind = options.Kind;
    }

    private Touch(Touch original, EventTarget target)
    {
        Identifier = original.Identifier;
        Target = target;
        ScreenX = original.ScreenX;
        ScreenY = original.ScreenY;
        ClientX = original.ClientX;
        ClientY = original.ClientY;
        PageX = original.PageX;
        PageY = original.PageY;
        RadiusX = original.RadiusX;
        RadiusY = original.RadiusY;
        RotationAngle = original.RotationAngle;
        Force = original.Force;
        AltitudeAngle = original.AltitudeAngle;
        AzimuthAngle = original.AzimuthAngle;
        Kind = original.Kind;
    }

    internal Touch ReplaceTarget(EventTarget target)
    {
        return target == Target
            ? this
            : new Touch(this, target);
    }
}
