using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// A rectangle with a place and a size, such as "xywh(10px 20px 50% 50%)".
internal sealed class CssSizedRectValue : CssValue
{
    private readonly CssValue _x;
    private readonly CssValue _y;
    private readonly CssValue _width;
    private readonly CssValue _height;
    private readonly CssShapeCorners? _corners;

    public CssSizedRectValue(CssValue x, CssValue y, CssValue width, CssValue height, CssShapeCorners? corners)
    {
        _x = x;
        _y = y;
        _width = width;
        _height = height;
        _corners = corners;
    }

    // The computed value has the form of "inset()".
    public override CssValue Compute(CssValueContext context)
    {
        var x = _x.Compute(context);
        var y = _y.Compute(context);
        var right = PositionValues.ReverseOffset(PositionValues.Add(x, _width.Compute(context)));
        var bottom = PositionValues.ReverseOffset(PositionValues.Add(y, _height.Compute(context)));
        return new CssInsetValue(new CssSidesValue([y, right, bottom, x]), _corners?.Compute(context));
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("xywh(");
        _x.AppendTo(output);
        output.Append(' ');
        _y.AppendTo(output);
        output.Append(' ');
        _width.AppendTo(output);
        output.Append(' ');
        _height.AppendTo(output);
        _corners?.AppendTo(output);
        output.Append(')');
    }
}
