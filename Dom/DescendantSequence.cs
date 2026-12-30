using System;

namespace HyperText.Dom;

// Some of the elements below a node, in document order.
internal sealed class DescendantSequence : LiveSequence
{
    private readonly Func<Element, bool> _isIncluded;

    public DescendantSequence(ContainerNode root, Func<Element, bool> isIncluded)
        : base(root)
    {
        _isIncluded = isIncluded;
    }

    protected override Node? FindNext(Node? node)
    {
        var next = (node ?? Root).GetNext(Root);
        while (next is not null && !(next is Element element && _isIncluded(element)))
        {
            next = next.GetNext(Root);
        }

        return next;
    }

    protected override Node? FindPrevious(Node node)
    {
        var previous = node.GetPrevious(Root);
        while (previous is not null && previous != Root && !(previous is Element element && _isIncluded(element)))
        {
            previous = previous.GetPrevious(Root);
        }

        return previous == Root
            ? null
            : previous;
    }
}
