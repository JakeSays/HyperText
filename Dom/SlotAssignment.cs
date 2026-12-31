using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

// Decides which children of an element are displayed in which slots of its shadow tree, and reports
// each slot whose nodes change. It exists from the first use on, and learns about every change
// after that.
internal abstract class SlotAssignment
{
    protected ShadowRoot Root { get; }

    protected Element Host => Root.Host!;

    protected SlotAssignment(ShadowRoot root)
    {
        Root = root;
    }

    // The node is a child of the host, and it is an element or a text. The result is null if it is
    // not displayed.
    public abstract SlotElement? FindSlot(Node node);

    // The slot is in the shadow tree.
    public abstract ImmutableArray<Node> GetNodes(SlotElement slot);

    public abstract bool HasNodes(SlotElement slot);

    // The node is a new child of the host, and it is an element or a text.
    public abstract void AddNode(Node node);

    // The node was a child of the host.
    public abstract void RemoveNode(Node node);

    // A part of the shadow tree is new. Nodes can move from other slots to the ones in it.
    public abstract void AddSlots(Node addedRoot);

    // Some neighbors were removed from the shadow tree, together with everything below them.
    public abstract void RemoveSlots(ReadOnlySpan<Node> removedRoots);

    // The slots report in the order of the tree. Those that were removed from it come last.
    protected void SignalInOrder(HashSet<SlotElement> slots)
    {
        if (slots.Count > 1)
        {
            foreach (var node in Root.Descendants)
            {
                if (node is SlotElement slot && slots.Remove(slot))
                {
                    slot.SignalChange();
                }
            }
        }

        foreach (var slot in slots)
        {
            slot.SignalChange();
        }
    }
}
