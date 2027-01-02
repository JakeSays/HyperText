using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// A circle or an ellipse, such as "circle(50px at 10px 20px)".
internal sealed class CssEllipseValue : CssValue
{
    private static readonly CssKeywordValue ClosestSide = CssKeywordValue.Create(CssValueKeyword.ClosestSide);

    // The radius of the circle, or the horizontal one of the ellipse. It can be a word such as
    // "closest-side".
    public CssValue RadiusX { get; }

    // The vertical radius, or null for a circle
    public CssValue? RadiusY { get; }

    // The place of the center, or null for the center of the box
    public CssPairValue? Center { get; }

    public bool IsCircle => RadiusY is null;

    public CssEllipseValue(CssValue radiusX, CssValue? radiusY, CssPairValue? center)
    {
        RadiusX = radiusX;
        RadiusY = radiusY;
        Center = center;
    }

    public static CssEllipseValue CreateCircle(CssValue? radius, CssPairValue? center)
    {
        return new CssEllipseValue(radius ?? ClosestSide, null, center);
    }

    public static CssEllipseValue CreateEllipse(CssValue? radiusX, CssValue? radiusY, CssPairValue? center)
    {
        return new CssEllipseValue(radiusX ?? ClosestSide, radiusY ?? ClosestSide, center);
    }

    public override CssValue Compute(CssValueContext context)
    {
        var center = Center is null
            ? null
            : (CssPairValue)PositionValues.ConvertPoint(Center.Compute(context));
        return new CssEllipseValue(RadiusX.Compute(context), RadiusY?.Compute(context), center);
    }

    public override void AppendTo(StringBuilder output)
    {
        var prefix = IsCircle
            ? "circle("
            : "ellipse(";
        output.Append(prefix);
        var start = output.Length;
        var isUsual = RadiusX == ClosestSide && (RadiusY is null || RadiusY == ClosestSide);
        if (!isUsual)
        {
            RadiusX.AppendTo(output);
            if (RadiusY is not null)
            {
                output.Append(' ');
                RadiusY.AppendTo(output);
            }
        }

        if (Center is not null)
        {
            if (output.Length > start)
            {
                output.Append(' ');
            }

            output.Append("at ");
            Center.AppendTo(output);
        }

        output.Append(')');
    }
}
