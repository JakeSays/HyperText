// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class GeometryStyleGroup
{
    public CssValueKeyword AlignmentBaseline { get; set; }

    public StyleLength BaselineShift { get; set; }

    public CssValueKeyword BaselineSource { get; set; }

    public CssValueKeyword BufferedRendering { get; set; }

    public StyleLength Cx { get; set; }

    public StyleLength Cy { get; set; }

    public CssValue D { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleColor FloodColor { get; set; }

    public float FloodOpacity { get; set; }

    public StyleColor LightingColor { get; set; }

    public StyleLength R { get; set; }

    public StyleLength Rx { get; set; }

    public StyleLength Ry { get; set; }

    public StyleColor StopColor { get; set; }

    public float StopOpacity { get; set; }

    public CssValueKeyword VectorEffect { get; set; }

    public StyleLength X { get; set; }

    public StyleLength Y { get; set; }

    public GeometryStyleGroup Clone()
    {
        return (GeometryStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(GeometryStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (AlignmentBaseline != other.AlignmentBaseline
            || BaselineShift != other.BaselineShift
            || BaselineSource != other.BaselineSource
            || Cx != other.Cx
            || Cy != other.Cy
            || !CssValue.AreEqual(D, other.D)
            || R != other.R
            || Rx != other.Rx
            || Ry != other.Ry
            || X != other.X
            || Y != other.Y)
        {
            return StyleChange.Layout;
        }

        if (FloodColor != other.FloodColor
            || FloodOpacity != other.FloodOpacity
            || LightingColor != other.LightingColor
            || StopColor != other.StopColor
            || StopOpacity != other.StopOpacity
            || VectorEffect != other.VectorEffect)
        {
            return StyleChange.Paint;
        }

        if (BufferedRendering != other.BufferedRendering)
        {
            return StyleChange.Invisible;
        }

        return StyleChange.None;
    }
}
