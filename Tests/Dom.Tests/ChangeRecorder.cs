using System;
using System.Collections.Generic;

namespace HyperText.Dom.Tests;

// Keeps a way back for every notice, as the undo list of an editor does.
internal sealed class ChangeRecorder : DocumentObserver
{
    private readonly Stack<Action> _reversals = new();

    public int Count => _reversals.Count;

    public void Reverse()
    {
        while (_reversals.TryPop(out var reversal))
        {
            reversal();
        }
    }

    protected internal override void NotifyNodesInserted(ContainerNode parent, Node first, Node last)
    {
        _reversals.Push(() =>
        {
            var node = first;
            while (node != last)
            {
                var next = node.NextSibling!;
                parent.RemoveChildUnchecked(node);
                node = next;
            }

            parent.RemoveChildUnchecked(last);
        });
    }

    protected internal override void NotifyNodesRemoved(ContainerNode parent, ReadOnlySpan<Node> nodes, Node? previous, Node? next)
    {
        var removedNodes = nodes.ToArray();
        _reversals.Push(() =>
        {
            var nodeBefore = next is null
                ? parent.LastChild
                : next.PreviousSibling;
            if (nodeBefore != previous)
            {
                throw new InvalidOperationException("The notice contains the wrong siblings.");
            }

            foreach (var node in removedNodes)
            {
                parent.InsertBeforeUnchecked(node, next);
            }
        });
    }

    protected internal override void NotifyAttributesChanged(Element element, AttributeSet previous)
    {
        _reversals.Push(() => element.Attributes = previous);
    }

    protected internal override void NotifyTextChanged(CharacterData node, int offset, string removedText, int insertedLength)
    {
        _reversals.Push(() => node.SetDataUnchecked(node.Data.Remove(offset, insertedLength).Insert(offset, removedText)));
    }
}
