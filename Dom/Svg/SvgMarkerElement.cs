using System;

namespace HyperText.Dom.Svg;

public sealed partial class SvgMarkerElement
{
    private const string OrientationAttribute = "orient";
    private const string AutoKeyword = "auto";
    private const string AutoStartReverseKeyword = "auto-start-reverse";

    /// <summary>
    /// The <c>orient</c> attribute, which is a keyword or an angle, or an empty string.
    /// </summary>
    public string Orientation
    {
        get => GetText(OrientationAttribute);
        set => SetText(OrientationAttribute, value);
    }

    /// <summary>
    /// The direction from the <c>orient</c> attribute. If this is missing or not valid, the marker
    /// has a fixed angle of 0.
    /// </summary>
    public SvgMarkerOrientation OrientationKind
    {
        get => Orientation switch
        {
            AutoKeyword => SvgMarkerOrientation.Auto,
            AutoStartReverseKeyword => SvgMarkerOrientation.AutoStartReverse,
            _ => SvgMarkerOrientation.Angle,
        };
        set => Orientation = value switch
        {
            SvgMarkerOrientation.Angle => OrientationAngle.ToString(),
            SvgMarkerOrientation.Auto => AutoKeyword,
            SvgMarkerOrientation.AutoStartReverse => AutoStartReverseKeyword,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "The direction is not defined."),
        };
    }

    /// <summary>
    /// The angle from the <c>orient</c> attribute. If this is something else, the value is 0.
    /// </summary>
    public SvgAngle OrientationAngle
    {
        get => SvgAngle.Parse(Orientation) ?? default;
        set => Orientation = value.ToString();
    }
}
