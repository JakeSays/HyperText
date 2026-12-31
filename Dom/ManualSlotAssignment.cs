using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

// Code decides which slot displays which child. A choice also stays while the node or the slot is
// somewhere else, and counts again after both have returned.
internal sealed class ManualSlotAssignment : SlotAssignment
{
    public ManualSlotAssignment(ShadowRoot root)
        : base(root)
    {
    }

    public override SlotElement? FindSlot(Node node)
    {
        return SlotElement.GetManualSlot(node) is { } slot && slot.GetRoot() == Root
            ? slot
            : null;
    }

    public override ImmutableArray<Node> GetNodes(SlotElement slot)
    {
        var nodes = ImmutableArray.CreateBuilder<Node>();
        foreach (var node in slot.ManualNodes)
        {
            if (node.Parent == Host)
            {
                nodes.Add(node);
            }
        }

        return nodes.DrainToImmutable();
    }

    public override bool HasNodes(SlotElement slot)
    {
        foreach (var node in slot.ManualNodes)
        {
            if (node.Parent == Host)
            {
                return true;
            }
        }

        return false;
    }

    public override void AddNode(Node node)
    {
        FindSlot(node)?.SignalChange();
    }

    public override void RemoveNode(Node node)
    {
        FindSlot(node)?.SignalChange();
    }

    public override void AddSlots(Node addedRoot)
    {
        SignalSlotsWithNodes(addedRoot);
    }

    public override void RemoveSlots(ReadOnlySpan<Node> removedRoots)
    {
        foreach (var root in removedRoots)
        {
            SignalSlotsWithNodes(root);
        }
    }

    // The slots of this tree have new choices. A comparison with the previous lists shows which of
    // them changed.
    public void SignalChangedSlots(Dictionary<SlotElement, ImmutableArray<Node>> previousNodes)
    {
        var changedSlots = new HashSet<SlotElement>();
        foreach (var previous in previousNodes)
        {
            if (!GetNodes(previous.Key).AsSpan().SequenceEqual(previous.Value.AsSpan()))
            {
                changedSlots.Add(previous.Key);
            }
        }

        SignalInOrder(changedSlots);
    }

    private void SignalSlotsWithNodes(Node subtree)
    {
        for (var node = subtree; node is not null; node = node.GetNext(subtree))
        {
            if (node is SlotElement slot && HasNodes(slot))
            {
                slot.SignalChange();
            }
        }
    }
}
