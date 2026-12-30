using System.Collections.Immutable;
using System.Text;

namespace HyperText.Css.Values;

// Four values for the top, the right, the bottom and the left side.
internal sealed class CssSidesValue : CssValue
{
    public CssValue Top { get; }

    public CssValue Right { get; }

    public CssValue Bottom { get; }

    public CssValue Left { get; }

    // The list contains one to four values. A missing side is the same as the opposite one.
    public CssSidesValue(ImmutableArray<CssValue> values)
    {
        const int LeftIndex = 3;
        Top = values[0];
        Right = values.Length > 1
            ? values[1]
            : Top;
        Bottom = values.Length > 2
            ? values[2]
            : Top;
        Left = values.Length > LeftIndex
            ? values[LeftIndex]
            : Right;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssSidesValue([Top.Compute(context), Right.Compute(context), Bottom.Compute(context), Left.Compute(context)]);
    }

    // The text leaves out the values that follow from the others.
    public override void AppendTo(StringBuilder output)
    {
        var top = Top.ToString();
        var right = Right.ToString();
        var bottom = Bottom.ToString();
        var left = Left.ToString();
        output.Append(top);
        if (right == top && bottom == top && left == top)
        {
            return;
        }

        output.Append(' ').Append(right);
        if (bottom == top && left == right)
        {
            return;
        }

        output.Append(' ').Append(bottom);
        if (left != right)
        {
            output.Append(' ').Append(left);
        }
    }
}
