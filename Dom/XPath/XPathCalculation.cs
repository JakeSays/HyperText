using System.Collections.Immutable;
using System.Diagnostics;

namespace HyperText.Dom.XPath;

// Numbers with "+" and "-" between them, or with "*", "div" and "mod".
internal sealed class XPathCalculation : XPathOperation
{
    public override XPathResultKind Kind => XPathResultKind.Number;

    public XPathCalculation(ImmutableArray<XPathTerm> operands, ImmutableArray<XPathOperator> operators)
        : base(operands, operators)
    {
    }

    public override XPathValue Evaluate(in XPathContext context)
    {
        return new XPathValue(EvaluateNumber(context));
    }

    public override double EvaluateNumber(in XPathContext context)
    {
        var result = Operands[0].EvaluateNumber(context);
        for (var i = 0; i < Operators.Length; i++)
        {
            result = Calculate(Operators[i], result, Operands[i + 1].EvaluateNumber(context));
        }

        return result;
    }

    // The operators are those of .NET. In particular, a remainder has the sign of the dividend.
    private static double Calculate(XPathOperator operation, double left, double right)
    {
        switch (operation)
        {
            case XPathOperator.Add:
                return left + right;
            case XPathOperator.Subtract:
                return left - right;
            case XPathOperator.Multiply:
                return left * right;
            case XPathOperator.Divide:
                return left / right;
            case XPathOperator.Modulo:
                return left % right;
            default:
                throw new UnreachableException();
        }
    }
}
