using HyperText.Css.Syntax;

namespace HyperText.Css.Math;

// The result of a calculation that only adds and scales lengths and percentages. Most calculations
// in style sheets do that.
internal readonly struct CssMathSum
{
    public double Pixels { get; }

    public double Percentage { get; }

    private CssMathSum(double pixels, double percentage)
    {
        Pixels = pixels;
        Percentage = percentage;
    }

    // The result is null if the calculation contains something else. All relative units have to be
    // computed before.
    public static CssMathSum? Create(CssMathNode node)
    {
        switch (node)
        {
            case CssMathNumber { Unit: CssUnit.Pixel } number:
                return new CssMathSum(number.Number, 0);
            case CssMathNumber { Unit: CssUnit.Percentage } number:
                return new CssMathSum(0, number.Number);
            case CssMathOperation { Operator: CssMathOperator.Add } sum when Create(sum.Operands[0]) is { } left && Create(sum.Operands[1]) is { } right:
                return new CssMathSum(left.Pixels + right.Pixels, left.Percentage + right.Percentage);
            case CssMathOperation { Operator: CssMathOperator.Subtract } sum when Create(sum.Operands[0]) is { } left && Create(sum.Operands[1]) is { } right:
                return new CssMathSum(left.Pixels - right.Pixels, left.Percentage - right.Percentage);
            case CssMathOperation { Operator: CssMathOperator.Multiply } product:
                return Multiply(product.Operands[0], product.Operands[1]) ?? Multiply(product.Operands[1], product.Operands[0]);
            default:
                return null;
        }
    }

    // The value as a calculation. Like in browsers, a length of zero does not appear in it.
    public CssMathNode ToNode()
    {
        var percentage = CssMathNumber.Create(Percentage, CssUnit.Percentage);
        if (Pixels == 0)
        {
            return percentage;
        }

        var pixels = CssMathNumber.Create(double.Abs(Pixels), CssUnit.Pixel);
        var mathOperator = Pixels < 0
            ? CssMathOperator.Subtract
            : CssMathOperator.Add;
        return CssMathBuilder.CreateArithmetic(percentage, pixels, mathOperator) ?? percentage;
    }

    private static CssMathSum? Multiply(CssMathNode value, CssMathNode factor)
    {
        return factor.Category is CssMathCategory.Number && factor.FindKnownNumber() is { } number && Create(value) is { } sum
            ? new CssMathSum(sum.Pixels * number, sum.Percentage * number)
            : null;
    }
}
