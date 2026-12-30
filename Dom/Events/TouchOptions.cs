namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="Touch" />.</summary>
public sealed class TouchOptions
{
    /// <summary>The horizontal place on the screen.</summary>
    public double ScreenX { get; set; }

    /// <summary>The vertical place on the screen.</summary>
    public double ScreenY { get; set; }

    /// <summary>The horizontal place in the visible part of the document.</summary>
    public double ClientX { get; set; }

    /// <summary>The vertical place in the visible part of the document.</summary>
    public double ClientY { get; set; }

    /// <summary>The horizontal place in the whole document.</summary>
    public double PageX { get; set; }

    /// <summary>The vertical place in the whole document.</summary>
    public double PageY { get; set; }

    /// <summary>The first radius of the ellipse that describes the contact area.</summary>
    public double RadiusX { get; set; }

    /// <summary>The second radius of the ellipse that describes the contact area.</summary>
    public double RadiusY { get; set; }

    /// <summary>The rotation of the ellipse in degrees.</summary>
    public double RotationAngle { get; set; }

    /// <summary>The pressure from 0 to 1.</summary>
    public double Force { get; set; }

    /// <summary>The angle between a pen and the screen in radians.</summary>
    public double AltitudeAngle { get; set; }

    /// <summary>The direction of a pen seen from above in radians.</summary>
    public double AzimuthAngle { get; set; }

    /// <summary>What touches the screen.</summary>
    public TouchKind Kind { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public TouchOptions()
    {
    }
}
