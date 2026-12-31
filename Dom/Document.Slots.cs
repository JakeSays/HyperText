using System;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

// Notifies the slots of shadow trees of changes. A document that lacks shadow roots skips all of
// this.
public sealed partial class Document
{
    internal bool HasShadowRoots { get; set; }

    // Before the first change, the assignment has to learn about the former state.
    internal void PrepareSlots(ContainerNode parent)
    {
        if (HasShadowRoots)
        {
            _ = (parent as Element)?.ShadowRoot?.Slots;
            _ = (parent.GetRoot() as ShadowRoot)?.Slots;
        }
    }

    internal void PrepareSlotAttribute(Element element, AttributeName name)
    {
        if (!HasShadowRoots)
        {
            return;
        }

        if (name.Attribute is HtmlAttribute.Slot)
        {
            _ = element.ParentElement?.ShadowRoot?.Slots;
        }
        else if (name.Attribute is HtmlAttribute.Name && element is SlotElement)
        {
            _ = (element.GetRoot() as ShadowRoot)?.Slots;
        }
    }

    private void UpdateSlotsAfterInsertion(ContainerNode parent, ReadOnlySpan<Node> nodes)
    {
        if (!HasShadowRoots)
        {
            return;
        }

        var ownSlots = (parent as Element)?.ShadowRoot?.Slots;
        var surroundingSlots = (parent.GetRoot() as ShadowRoot)?.Slots;
        foreach (var node in nodes)
        {
            if (ownSlots is not null && node.IsSlottable)
            {
                ownSlots.AddNode(node);
            }

            if (surroundingSlots is null)
            {
                continue;
            }

            // If a slot lacks assigned nodes, it displays its children, and one of them is new.
            if (parent is SlotElement slot && !surroundingSlots.HasNodes(slot))
            {
                slot.SignalChange();
            }

            surroundingSlots.AddSlots(node);
        }
    }

    private void UpdateSlotsAfterRemoval(ContainerNode parent, ReadOnlySpan<Node> nodes)
    {
        if (!HasShadowRoots)
        {
            return;
        }

        if ((parent as Element)?.ShadowRoot?.Slots is { } ownSlots)
        {
            foreach (var node in nodes)
            {
                if (node.IsSlottable)
                {
                    ownSlots.RemoveNode(node);
                }
            }
        }

        if ((parent.GetRoot() as ShadowRoot)?.Slots is { } surroundingSlots)
        {
            if (parent is SlotElement slot && !surroundingSlots.HasNodes(slot))
            {
                slot.SignalChange();
            }

            surroundingSlots.RemoveSlots(nodes);
        }
    }

    private void UpdateSlotsAfterAttributeChange(Element element, AttributeSet previous)
    {
        if (!HasShadowRoots)
        {
            return;
        }

        if (element.ParentElement?.ShadowRoot?.Slots is NamedSlotAssignment ownSlots)
        {
            var oldName = previous.GetValue(HtmlAttribute.Slot) ?? "";
            if (oldName != element.SlotName)
            {
                ownSlots.RenameNode(oldName, element.SlotName);
            }
        }

        if (element is SlotElement slot && slot.GetRoot() is ShadowRoot { Slots: NamedSlotAssignment surroundingSlots })
        {
            var oldName = previous.GetValue(HtmlAttribute.Name) ?? "";
            if (oldName != slot.NameAttribute)
            {
                surroundingSlots.RenameSlot(slot, oldName);
            }
        }
    }
}
