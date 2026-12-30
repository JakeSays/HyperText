using System.Collections.Generic;

namespace HyperText.Dom.XPath;

// A condition in square brackets. A number stands for the node at this position.
internal sealed class XPathPredicate
{
    private readonly XPathTerm _condition;

    // Whether the other nodes of the list matter.
    public bool IsPositional => _condition.Kind is XPathResultKind.Number || _condition.DependsOnPosition;

    // The last position that can fit, if the condition is a constant number.
    public int MaximumPosition { get; } = int.MaxValue;

    public XPathPredicate(XPathTerm condition)
    {
        _condition = condition;
        if (condition is XPathConstant { Kind: XPathResultKind.Number })
        {
            // The conversion never overflows.
            var number = condition.EvaluateNumber(default);
            MaximumPosition = (int)number;
        }
    }

    public bool IsTrue(in XPathContext context)
    {
        return _condition.Kind is XPathResultKind.Number
            ? _condition.EvaluateNumber(context) == context.Position
            : _condition.EvaluateBoolean(context);
    }

    // Removes nodes from the list. Those before the start do not belong to the same list.
    public void Filter(List<Node> nodes, int start)
    {
        var size = nodes.Count - start;
        var end = start;
        for (var i = start; i < nodes.Count; i++)
        {
            var context = new XPathContext(nodes[i], i - start + 1, size);
            if (IsTrue(context))
            {
                nodes[end] = nodes[i];
                end++;
            }
        }

        nodes.RemoveRange(end, nodes.Count - end);
    }
}
