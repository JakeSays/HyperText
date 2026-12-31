using System.Collections.Immutable;

namespace HyperText.Dom.XPath;

// A list of nodes with conditions after it, such as (//a)[1]. The positions are those of the
// document order.
internal sealed class XPathFilter : XPathTerm
{
    private readonly XPathTerm _operand;
    private readonly ImmutableArray<XPathPredicate> _predicates;

    public override XPathResultKind Kind => XPathResultKind.Nodes;

    public override bool DependsOnPosition => _operand.DependsOnPosition;

    public XPathFilter(XPathTerm operand, ImmutableArray<XPathPredicate> predicates)
    {
        _operand = operand;
        _predicates = predicates;
    }

    public override XPathValue Evaluate(in XPathContext context)
    {
        var nodes = _operand.Evaluate(context).Nodes;
        foreach (var predicate in _predicates)
        {
            predicate.Filter(nodes, 0);
        }

        return new XPathValue(nodes);
    }
}
