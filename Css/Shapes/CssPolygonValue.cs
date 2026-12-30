using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// A shape of straight lines, such as "polygon(0 0, 100% 0, 50% 100%)".
internal sealed class CssPolygonValue : CssValue
{
    // Pairs of a horizontal and a vertical place
    public ImmutableArray<CssValue> Points { get; }

    // The radius of the corners, or null for sharp ones
    public CssValue? CornerRadius { get; }

    // Whether an area inside of two parts of the line is outside of the shape.
    public bool IsEvenOdd { get; }

    public CssPolygonValue(ImmutableArray<CssValue> points, CssValue? cornerRadius, bool isEvenOdd)
    {
        Points = points;
        CornerRadius = cornerRadius;
        IsEvenOdd = isEvenOdd;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssPolygonValue(ComputeAll(Points, context), CornerRadius?.Compute(context), IsEvenOdd);
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("polygon(");
        var start = output.Length;
        if (IsEvenOdd)
        {
            output.Append("evenodd");
        }

        if (CornerRadius is not null and not CssNumericValue { Number: 0 })
        {
            if (output.Length > start)
            {
                output.Append(' ');
            }

            output.Append("round ");
            CornerRadius.AppendTo(output);
        }

        if (output.Length > start)
        {
            output.Append(", ");
        }

        CssListValue.AppendValues(output, Points, CssListSeparator.Comma);
        output.Append(')');
    }
}
