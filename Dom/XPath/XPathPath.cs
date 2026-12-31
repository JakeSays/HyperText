using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Dom.XPath;

// Steps that start at the context node, at the root of the tree or at the nodes of another term.
internal sealed class XPathPath : XPathTerm
{
    private readonly XPathTerm? _start;
    private readonly bool _isAbsolute;
    private readonly ImmutableArray<XPathStep> _steps;

    // Whether the path is only a single step from the context node.
    private readonly bool _isSingleStep;

    public override XPathResultKind Kind => XPathResultKind.Nodes;

    public override bool DependsOnPosition => _start is { DependsOnPosition: true };

    // Whether the path is the name of a single attribute. Its value is available directly from the
    // element.
    public bool IsAttribute => _isSingleStep && _steps[0].IsAttribute;

    private bool IsContextNode => _isSingleStep && _steps[0].IsAnySelf;

    public XPathPath(bool isAbsolute, ImmutableArray<XPathStep> steps)
    {
        _isAbsolute = isAbsolute;
        _steps = CombineSteps(steps);
        _isSingleStep = !isAbsolute && _steps.Length == 1;
    }

    public XPathPath(XPathTerm start, ImmutableArray<XPathStep> steps)
    {
        _start = start;
        _steps = CombineSteps(steps);
    }

    public override XPathValue Evaluate(in XPathContext context)
    {
        var nodes = FindStart(context);
        foreach (var step in _steps)
        {
            nodes = step.FindNodes(nodes);
        }

        return new XPathValue(nodes);
    }

    public override bool EvaluateBoolean(in XPathContext context)
    {
        var nodes = FindStart(context);
        if (_steps.IsEmpty)
        {
            return nodes.Count > 0;
        }

        foreach (var step in _steps.AsSpan(..^1))
        {
            nodes = step.FindNodes(nodes);
        }

        return nodes.Exists(_steps[^1].HasNodes);
    }

    public override double EvaluateNumber(in XPathContext context)
    {
        return XPathNumbers.Parse(EvaluateText(context));
    }

    public override string EvaluateText(in XPathContext context)
    {
        if (IsContextNode)
        {
            return XPathValue.GetText(context.Node);
        }

        return IsAttribute
            ? FindAttributeValue(context.Node) ?? ""
            : base.EvaluateText(context);
    }

    // Only for a path that is the name of an attribute.
    public string? FindAttributeValue(Node contextNode)
    {
        return _steps[0].FindAttributeValue(contextNode);
    }

    private List<Node> FindStart(in XPathContext context)
    {
        if (_start is not null)
        {
            return _start.Evaluate(context).Nodes;
        }

        var node = _isAbsolute
            ? XPathNodeOrder.GetRoot(context.Node)
            : context.Node;
        return [node];
    }

    private static ImmutableArray<XPathStep> CombineSteps(ImmutableArray<XPathStep> steps)
    {
        var result = ImmutableArray.CreateBuilder<XPathStep>(steps.Length);
        foreach (var step in steps)
        {
            if (result.Count > 0 && result[^1].IsAnyDescendantOrSelf && step.CombineWithDescendants() is { } combination)
            {
                result[^1] = combination;
            }
            else
            {
                result.Add(step);
            }
        }

        return result.ToImmutable();
    }
}
