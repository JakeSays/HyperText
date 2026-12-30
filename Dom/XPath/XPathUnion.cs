using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace HyperText.Dom.XPath;

// Lists of nodes with "|" between them.
internal sealed class XPathUnion : XPathTerm
{
    private readonly ImmutableArray<XPathTerm> _operands;

    public override XPathResultKind Kind => XPathResultKind.Nodes;

    public override bool DependsOnPosition { get; }

    public XPathUnion(ImmutableArray<XPathTerm> operands)
    {
        _operands = operands;
        DependsOnPosition = operands.Any(operand => operand.DependsOnPosition);
    }

    public override XPathValue Evaluate(in XPathContext context)
    {
        var result = _operands[0].Evaluate(context).Nodes;
        var knownNodes = new HashSet<Node>(result);
        foreach (var operand in _operands.AsSpan(1..))
        {
            foreach (var node in operand.Evaluate(context).Nodes)
            {
                if (knownNodes.Add(node))
                {
                    result.Add(node);
                }
            }
        }

        XPathNodeOrder.Sort(result);
        return new XPathValue(result);
    }

    public override bool EvaluateBoolean(in XPathContext context)
    {
        foreach (var operand in _operands)
        {
            if (operand.EvaluateBoolean(context))
            {
                return true;
            }
        }

        return false;
    }
}
