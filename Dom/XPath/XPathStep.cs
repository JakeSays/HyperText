using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace HyperText.Dom.XPath;

// The part of a path between two slashes.
internal sealed class XPathStep
{
    private readonly XPathNodeTest _test;
    private readonly ImmutableArray<XPathPredicate> _predicates;

    // Whether each condition only depends on the node itself. Then the search checks them
    // immediately, and can stop early.
    private readonly bool _checksImmediately;

    public XPathAxis Axis { get; }

    // Whether this is the step that "//" stands for.
    public bool IsAnyDescendantOrSelf => Axis is XPathAxis.DescendantOrSelf && _test.IsAnyNode && _predicates.IsEmpty;

    // Whether this is the step that "." stands for.
    public bool IsAnySelf => Axis is XPathAxis.Self && _test.IsAnyNode && _predicates.IsEmpty;

    // Whether this is only the name of a single attribute.
    public bool IsAttribute => Axis is XPathAxis.Attribute && _test.IsSingleName && _predicates.IsEmpty;

    // The axes that go back find the closest nodes first.
    private bool IsReverse => Axis is XPathAxis.Ancestor or XPathAxis.AncestorOrSelf or XPathAxis.Preceding or XPathAxis.PrecedingSibling;

    public XPathStep(XPathAxis axis, XPathNodeTest test, ImmutableArray<XPathPredicate> predicates)
    {
        Axis = axis;
        _test = test;
        _predicates = predicates;
        _checksImmediately = !predicates.Any(predicate => predicate.IsPositional);
    }

    // Combines this step with "//" in front of it, so that the search does not need a list of all
    // nodes in between. The result is null if the positions in the conditions would change.
    public XPathStep? CombineWithDescendants()
    {
        var isBelow = Axis is XPathAxis.Child or XPathAxis.Descendant;
        if (!_checksImmediately || !(isBelow || Axis is XPathAxis.Self or XPathAxis.DescendantOrSelf))
        {
            return null;
        }

        var axis = isBelow
            ? XPathAxis.Descendant
            : XPathAxis.DescendantOrSelf;
        return new XPathStep(axis, _test, _predicates);
    }

    // Both lists are in document order, with each node once.
    public List<Node> FindNodes(List<Node> contextNodes)
    {
        var result = new List<Node>();
        if (contextNodes.Count == 1)
        {
            FindNodes(contextNodes[0], result);
            return result;
        }

        switch (Axis)
        {
            case XPathAxis.Self:
            case XPathAxis.Attribute:
            case XPathAxis.Namespace:
                foreach (var node in contextNodes)
                {
                    FindNodes(node, result);
                }

                return result;
            case XPathAxis.Child:
                FindChildren(contextNodes, result);
                return result;
            case XPathAxis.Descendant when _checksImmediately:
                FindDescendants(contextNodes, result);
                return result;
            case XPathAxis.Ancestor:
            case XPathAxis.AncestorOrSelf:
            case XPathAxis.Descendant:
            case XPathAxis.DescendantOrSelf:
            case XPathAxis.Following:
            case XPathAxis.FollowingSibling:
            case XPathAxis.Parent:
            case XPathAxis.Preceding:
            case XPathAxis.PrecedingSibling:
                return FindDistinctNodes(contextNodes);
            default:
                throw new InvalidOperationException("The axis is unknown.");
        }
    }

    // Whether there is any node, which is often faster to find out than all nodes.
    public bool HasNodes(Node contextNode)
    {
        if (IsAttribute)
        {
            return FindAttributeValue(contextNode) is not null;
        }

        var result = new List<Node>();
        if (_checksImmediately)
        {
            Search(contextNode, result, 1);
        }
        else
        {
            FindNodes(contextNode, result);
        }

        return result.Count > 0;
    }

    // For the axis of attributes. The result is null if there is none.
    public string? FindAttributeValue(Node contextNode)
    {
        if (contextNode is Element element)
        {
            foreach (var attribute in element.Attributes.Entries)
            {
                if (_test.MatchesAttribute(element, attribute.Name))
                {
                    return attribute.Value;
                }
            }
        }

        return null;
    }

    private void FindChildren(List<Node> contextNodes, List<Node> result)
    {
        // The children of one node are between those of another one if one contains the other.
        var isSorted = true;
        Node? previous = null;
        foreach (var node in contextNodes)
        {
            isSorted = isSorted && previous?.Contains(node) != true;
            previous = node;
            FindNodes(node, result);
        }

        if (!isSorted)
        {
            XPathNodeOrder.Sort(result);
        }
    }

    // Everything below a node inside of another one is in the result already.
    private void FindDescendants(List<Node> contextNodes, List<Node> result)
    {
        Node? previous = null;
        foreach (var node in contextNodes)
        {
            if (previous?.Contains(node) != true)
            {
                previous = node;
                FindNodes(node, result);
            }
        }
    }

    private List<Node> FindDistinctNodes(List<Node> contextNodes)
    {
        var knownNodes = new HashSet<Node>();
        var result = new List<Node>();
        var nodes = new List<Node>();
        foreach (var contextNode in contextNodes)
        {
            nodes.Clear();
            FindNodes(contextNode, nodes);
            foreach (var node in nodes)
            {
                if (knownNodes.Add(node))
                {
                    result.Add(node);
                }
            }
        }

        XPathNodeOrder.Sort(result);
        return result;
    }

    // Adds the nodes for a single context node in document order.
    private void FindNodes(Node contextNode, List<Node> result)
    {
        var start = result.Count;
        if (_checksImmediately)
        {
            Search(contextNode, result, int.MaxValue);
        }
        else
        {
            // With a constant as the first condition, such as [1], the nodes after this position do
            // not matter.
            var maximumPosition = _predicates[0].MaximumPosition;
            if (maximumPosition < 1)
            {
                return;
            }

            var maximumCount = maximumPosition == int.MaxValue
                ? int.MaxValue
                : start + maximumPosition;
            Search(contextNode, result, maximumCount);
            foreach (var predicate in _predicates)
            {
                predicate.Filter(result, start);
            }
        }

        if (IsReverse)
        {
            result.Reverse(start, result.Count - start);
        }
    }

    // Adds nodes in the order of the axis, until the list has the maximum count.
    private void Search(Node contextNode, List<Node> result, int maximumCount)
    {
        // An attribute is not a child of its element, but the element is its parent.
        var element = (contextNode as AttributeNode)?.OwnerElement;
        switch (Axis)
        {
            case XPathAxis.Self:
                Add(contextNode, result, maximumCount);
                break;
            case XPathAxis.Child:
                SearchSiblings(contextNode.FirstChild, result, maximumCount);
                break;
            case XPathAxis.FollowingSibling:
                SearchSiblings(contextNode.NextSibling, result, maximumCount);
                break;
            case XPathAxis.PrecedingSibling:
                for (var node = contextNode.PreviousSibling; node is not null && Add(node, result, maximumCount);)
                {
                    node = node.PreviousSibling;
                }

                break;
            case XPathAxis.Parent:
                if ((element ?? contextNode.Parent) is { } parent)
                {
                    Add(parent, result, maximumCount);
                }

                break;
            case XPathAxis.Ancestor:
                SearchAncestors(element ?? contextNode.Parent, result, maximumCount);
                break;
            case XPathAxis.AncestorOrSelf:
                if (Add(contextNode, result, maximumCount))
                {
                    SearchAncestors(element ?? contextNode.Parent, result, maximumCount);
                }

                break;
            case XPathAxis.Descendant:
                SearchTree(contextNode.GetNext(contextNode), contextNode, result, maximumCount);
                break;
            case XPathAxis.DescendantOrSelf:
                SearchTree(contextNode, contextNode, result, maximumCount);
                break;
            case XPathAxis.Following:
                SearchFollowing(contextNode, element, result, maximumCount);
                break;
            case XPathAxis.Preceding:
                SearchPreceding(element ?? contextNode, result, maximumCount);
                break;
            case XPathAxis.Attribute:
                SearchAttributes(contextNode, result, maximumCount);
                break;
            case XPathAxis.Namespace:
                // The nodes of this axis do not exist in the DOM.
                break;
            default:
                throw new InvalidOperationException("The axis is unknown.");
        }
    }

    private void SearchSiblings(Node? first, List<Node> result, int maximumCount)
    {
        var node = first;
        while (node is not null && Add(node, result, maximumCount))
        {
            node = node.NextSibling;
        }
    }

    private void SearchAncestors(Node? first, List<Node> result, int maximumCount)
    {
        var node = first;
        while (node is not null && Add(node, result, maximumCount))
        {
            node = node.Parent;
        }
    }

    private void SearchTree(Node? first, Node subtree, List<Node> result, int maximumCount)
    {
        var node = first;
        while (node is not null && Add(node, result, maximumCount))
        {
            node = node.GetNext(subtree);
        }
    }

    // The children of an element come after its attributes, and are not inside of these.
    private void SearchFollowing(Node contextNode, Element? element, List<Node> result, int maximumCount)
    {
        var root = XPathNodeOrder.GetRoot(contextNode);
        var first = element is null
            ? contextNode.GetNextSkippingChildren(root)
            : element.GetNext(root);
        SearchTree(first, root, result, maximumCount);
    }

    // Ancestors are not a part of this axis.
    private void SearchPreceding(Node start, List<Node> result, int maximumCount)
    {
        var root = start.GetRoot();
        var ancestor = start.Parent;
        for (var node = start.GetPrevious(root); node is not null; node = node.GetPrevious(root))
        {
            if (node == ancestor)
            {
                ancestor = ancestor.Parent;
            }
            else if (!Add(node, result, maximumCount))
            {
                return;
            }
        }
    }

    private void SearchAttributes(Node contextNode, List<Node> result, int maximumCount)
    {
        if (contextNode is not Element element)
        {
            return;
        }

        foreach (var attribute in element.Attributes.Entries)
        {
            if (!_test.MatchesAttribute(element, attribute.Name))
            {
                continue;
            }

            var node = element.GetAttributeNode(attribute.Name)!;
            if (!_checksImmediately || AreConditionsTrue(node))
            {
                result.Add(node);
            }

            if (result.Count >= maximumCount)
            {
                return;
            }
        }
    }

    // The result is true if the search has to continue.
    private bool Add(Node node, List<Node> result, int maximumCount)
    {
        if (_test.Matches(node) && (!_checksImmediately || AreConditionsTrue(node)))
        {
            result.Add(node);
        }

        return result.Count < maximumCount;
    }

    private bool AreConditionsTrue(Node node)
    {
        // The position does not matter for these conditions.
        var context = new XPathContext(node, 1, 1);
        foreach (var predicate in _predicates)
        {
            if (!predicate.IsTrue(context))
            {
                return false;
            }
        }

        return true;
    }
}
