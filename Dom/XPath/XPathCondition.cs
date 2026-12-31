using System.Collections.Immutable;

namespace HyperText.Dom.XPath;

// Operands with "or" or "and" between them. The first one that decides the result ends the
// evaluation.
internal sealed class XPathCondition : XPathOperation
{
    public override XPathResultKind Kind => XPathResultKind.Boolean;

    public XPathCondition(ImmutableArray<XPathTerm> operands, ImmutableArray<XPathOperator> operators)
        : base(operands, operators)
    {
    }

    public override XPathValue Evaluate(in XPathContext context)
    {
        return new XPathValue(EvaluateBoolean(context));
    }

    public override bool EvaluateBoolean(in XPathContext context)
    {
        // All operators of a list are the same.
        var decidingValue = Operators[0] is XPathOperator.Or;
        foreach (var operand in Operands)
        {
            if (operand.EvaluateBoolean(context) == decidingValue)
            {
                return decidingValue;
            }
        }

        return !decidingValue;
    }
}
