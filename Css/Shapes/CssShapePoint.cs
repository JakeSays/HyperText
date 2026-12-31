using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// A point of "shape()" that bends a curve.
internal sealed class CssShapePoint
{
    public CssPairValue Point { get; }

    // What the coordinates relate to: "origin" for the box, or "start" or "end" for the ends of the
    // curve
    public CssValueKeyword Base { get; }

    public CssShapePoint(CssPairValue point, CssValueKeyword baseKeyword)
    {
        Point = point;
        Base = baseKeyword;
    }

    public CssShapePoint Compute(CssValueContext context)
    {
        return new CssShapePoint((CssPairValue)PositionValues.ConvertPoint(Point.Compute(context)), Base);
    }

    // The text only contains the base if it is another one than the usual one of the command.
    public void AppendTo(StringBuilder output, bool isRelative)
    {
        Point.AppendTo(output);
        var usualBase = isRelative
            ? CssValueKeyword.Start
            : CssValueKeyword.Origin;
        if (Base != usualBase)
        {
            output.Append(" from ").Append(CssValueKeywords.GetText(Base));
        }
    }
}
