using System;

namespace HyperText.Dom;

// Some or all of the children of a node.
internal sealed class ChildSequence : LiveSequence
{
    private readonly Func<Node, bool> _isIncluded;

    public ChildSequence(ContainerNode root, Func<Node, bool> isIncluded)
        : base(root)
    {
        _isIncluded = isIncluded;
    }

    protected override Node? FindNext(Node? node)
    {
        var next = node is null
            ? Root.FirstChild
            : node.NextSibling;
        while (next is not null && !_isIncluded(next))
        {
            next = next.NextSibling;
        }

        return next;
    }

    protected override Node? FindPrevious(Node node)
    {
        var previous = node.PreviousSibling;
        while (previous is not null && !_isIncluded(previous))
        {
            previous = previous.PreviousSibling;
        }

        return previous;
    }
}
