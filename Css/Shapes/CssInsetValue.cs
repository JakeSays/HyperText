using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// A rectangle whose edges have a distance from those of a box, such as "inset(10px 20px round
// 5px)".
internal sealed class CssInsetValue : CssValue
{
    public CssSidesValue Distances { get; }

    public CssShapeCorners? Corners { get; }

    public CssInsetValue(CssSidesValue distances, CssShapeCorners? corners)
    {
        Distances = distances;
        Corners = corners;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssInsetValue((CssSidesValue)Distances.Compute(context), Corners?.Compute(context));
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("inset(");
        Distances.AppendTo(output);
        Corners?.AppendTo(output);
        output.Append(')');
    }
}
