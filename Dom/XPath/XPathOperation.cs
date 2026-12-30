using System.Collections.Immutable;
using System.Linq;

namespace HyperText.Dom.XPath;

// Operands with operators of the same precedence between them. They are in a single list and not inside of each other, so
// that a long expression does not need a deep recursion.
internal abstract class XPathOperation : XPathTerm
{
    protected ImmutableArray<XPathTerm> Operands { get; }

    // The first one is in front of the second operand.
    protected ImmutableArray<XPathOperator> Operators { get; }

    public override bool DependsOnPosition { get; }

    protected XPathOperation(ImmutableArray<XPathTerm> operands, ImmutableArray<XPathOperator> operators)
    {
        Operands = operands;
        Operators = operators;
        DependsOnPosition = operands.Any(operand => operand.DependsOnPosition);
    }
}
