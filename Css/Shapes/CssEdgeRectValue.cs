using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// A rectangle with the places of its edges, such as "rect(10px 50px 60px auto)". All of them relate to the corner at the top
// left.
internal sealed class CssEdgeRectValue : CssValue
{
    private readonly CssValue _top;
    private readonly CssValue _right;
    private readonly CssValue _bottom;
    private readonly CssValue _left;
    private readonly CssShapeCorners? _corners;

    public CssEdgeRectValue(CssValue top, CssValue right, CssValue bottom, CssValue left, CssShapeCorners? corners)
    {
        _top = top;
        _right = right;
        _bottom = bottom;
        _left = left;
        _corners = corners;
    }

    // The computed value has the form of "inset()".
    public override CssValue Compute(CssValueContext context)
    {
        var distances = new CssSidesValue(
        [
            FindDistance(_top, false, context),
            FindDistance(_right, true, context),
            FindDistance(_bottom, true, context),
            FindDistance(_left, false, context),
        ]);
        return new CssInsetValue(distances, _corners?.Compute(context));
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("rect(");
        _top.AppendTo(output);
        output.Append(' ');
        _right.AppendTo(output);
        output.Append(' ');
        _bottom.AppendTo(output);
        output.Append(' ');
        _left.AppendTo(output);
        _corners?.AppendTo(output);
        output.Append(')');
    }

    // The word "auto" stands for the edge of the box.
    private static CssValue FindDistance(CssValue edge, bool isAtEnd, CssValueContext context)
    {
        if (edge is CssKeywordValue)
        {
            return CssNumericValue.Create(0, CssUnit.Percentage);
        }

        var place = edge.Compute(context);
        return isAtEnd
            ? PositionValues.ReverseOffset(place)
            : place;
    }
}
