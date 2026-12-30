using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// What an arc of "shape()" has besides its end.
internal sealed class CssShapeArc
{
    public CssValue RadiusX { get; }

    // The vertical radius, or null if a single one is for both directions
    public CssValue? RadiusY { get; }

    public CssValue Angle { get; }

    // Whether the arc is the longer one of the two that are possible.
    public bool IsLarge { get; }

    public bool IsClockwise { get; }

    public CssShapeArc(CssValue radiusX, CssValue? radiusY, CssValue angle, bool isLarge, bool isClockwise)
    {
        RadiusX = radiusX;
        RadiusY = radiusY;
        Angle = angle;
        IsLarge = isLarge;
        IsClockwise = isClockwise;
    }

    public CssShapeArc Compute(CssValueContext context)
    {
        return new CssShapeArc(RadiusX.Compute(context), RadiusY?.Compute(context), Angle.Compute(context), IsLarge, IsClockwise);
    }

    public void AppendTo(StringBuilder output)
    {
        output.Append(" of ");
        RadiusX.AppendTo(output);
        if (RadiusY is not null)
        {
            output.Append(' ');
            RadiusY.AppendTo(output);
        }

        if (IsClockwise)
        {
            output.Append(" cw");
        }

        if (IsLarge)
        {
            output.Append(" large");
        }

        if (Angle is not CssNumericValue { Number: 0 })
        {
            output.Append(" rotate ");
            Angle.AppendTo(output);
        }
    }
}
