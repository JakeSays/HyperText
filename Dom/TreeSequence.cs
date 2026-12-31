using System;

namespace HyperText.Dom;

// Some of the elements in the whole tree that contains a certain element, such as all fields that
// belong to a form. When the element moves to another tree, the collection follows it.
internal sealed class TreeSequence : LiveSequence
{
    private readonly Func<Element, bool> _isIncluded;

    public TreeSequence(ContainerNode anchor, Func<Element, bool> isIncluded)
        : base(anchor)
    {
        _isIncluded = isIncluded;
    }

    protected override Node? FindNext(Node? node)
    {
        var treeRoot = Root.GetRoot();
        var next = node is null
            ? treeRoot
            : node.GetNext(treeRoot);
        while (next is not null && !(next is Element element && _isIncluded(element)))
        {
            next = next.GetNext(treeRoot);
        }

        return next;
    }

    protected override Node? FindPrevious(Node node)
    {
        var treeRoot = Root.GetRoot();
        var previous = node.GetPrevious(treeRoot);
        while (previous is not null && !(previous is Element element && _isIncluded(element)))
        {
            previous = previous.GetPrevious(treeRoot);
        }

        return previous;
    }
}
