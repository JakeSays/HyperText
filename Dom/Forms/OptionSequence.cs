using System;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

// The options that belong to a "select" element. They can be inside of groups and of elements for
// the layout, but not inside of another control.
internal sealed class OptionSequence : LiveSequence
{
    private readonly Func<OptionElement, bool> _isIncluded;

    public OptionSequence(SelectElement select, Func<OptionElement, bool> isIncluded)
        : base(select)
    {
        _isIncluded = isIncluded;
    }

    protected override Node? FindNext(Node? node)
    {
        var next = node is null
            ? Root.FirstChild
            : GetFollowing(node);
        while (next is not null && !IsIncluded(next))
        {
            next = GetFollowing(next);
        }

        return next;
    }

    protected override Node? FindPrevious(Node node)
    {
        var previous = GetPreceding(node);
        while (previous is not null && !IsIncluded(previous))
        {
            previous = GetPreceding(previous);
        }

        return previous;
    }

    private bool IsIncluded(Node node)
    {
        return node is OptionElement option && _isIncluded(option);
    }

    private Node? GetFollowing(Node node)
    {
        return SelectElement.IsOptionBoundary(node, Root)
            ? node.GetNextSkippingChildren(Root)
            : node.GetNext(Root);
    }

    // The previous node can be deep inside of an element whose content does not count. Then that
    // element comes next.
    private Node? GetPreceding(Node node)
    {
        var previous = node.GetPrevious(Root);
        if (previous is null || previous == Root)
        {
            return null;
        }

        var result = previous;
        for (var ancestor = previous.Parent; ancestor is not null && ancestor != Root; ancestor = ancestor.Parent)
        {
            if (SelectElement.IsOptionBoundary(ancestor, Root))
            {
                result = ancestor;
            }
        }

        return result;
    }
}
