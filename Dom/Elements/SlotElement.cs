using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using HyperText.Dom.Events;

namespace HyperText.Dom.Elements;

public sealed partial class SlotElement
{
    private const string ChangeType = "slotchange";

    // The slot that code chose for a node. Hardly any node has one.
    private static readonly ConditionalWeakTable<Node, SlotElement> ManualSlots = [];

    // The opposite direction, in the order that code chose.
    private WeakList<Node>? _manualNodes;

    /// <summary>
    /// The children of the host that this slot displays. If there are none, the slot displays its
    /// own children instead.
    /// </summary>
    public ImmutableArray<Node> AssignedNodes => FindAssignment() is { } assignment
        ? assignment.GetNodes(this)
        : [];

    /// <summary>The elements among the <see cref="AssignedNodes" />.</summary>
    public ImmutableArray<Element> AssignedElements => SelectElements(AssignedNodes);

    internal List<Node> ManualNodes => _manualNodes?.GetItems() ?? [];

    internal bool HasAssignedNodes => FindAssignment() is { } assignment && assignment.HasNodes(this);

    /// <summary>
    /// Lists what the slot finally displays: the assigned nodes, or its own children if there are
    /// none. In place of another slot, the list contains the nodes that this one displays.
    /// </summary>
    /// <returns>The elements and texts, or nothing if the slot is not in a shadow tree.</returns>
    public ImmutableArray<Node> GetFlattenedNodes()
    {
        var nodes = ImmutableArray.CreateBuilder<Node>();
        var pending = new Stack<Node>();
        pending.Push(this);
        while (pending.TryPop(out var node))
        {
            if (node is not SlotElement slot || slot.FindAssignment() is not { } assignment)
            {
                if (node != this)
                {
                    nodes.Add(node);
                }

                continue;
            }

            // The first node has to be on top of the stack.
            var assignedNodes = assignment.GetNodes(slot);
            for (var i = assignedNodes.Length; i >= 1; i--)
            {
                pending.Push(assignedNodes[i - 1]);
            }

            for (var child = slot.LastChild; child is not null && assignedNodes.IsEmpty; child = child.PreviousSibling)
            {
                if (child.IsSlottable)
                {
                    pending.Push(child);
                }
            }
        }

        return nodes.DrainToImmutable();
    }

    /// <summary>
    /// Lists the elements that the slot finally displays, as <see cref="GetFlattenedNodes" /> does
    /// for all nodes.
    /// </summary>
    /// <returns>The elements.</returns>
    public ImmutableArray<Element> GetFlattenedElements()
    {
        return SelectElements(GetFlattenedNodes());
    }

    /// <summary>
    /// Chooses the nodes that this slot displays. This only matters in a shadow tree with
    /// <see cref="SlotAssignmentMode.Manual" />, and only for nodes that are children of its host.
    /// </summary>
    /// <param name="nodes">
    /// Elements and texts, which replace the former choice. Other slots lose them.
    /// </param>
    /// <exception cref="ArgumentException">
    /// One of the nodes is neither an element nor a text.
    /// </exception>
    public void Assign(params ReadOnlySpan<Node> nodes)
    {
        foreach (var node in nodes)
        {
            if (!node.IsSlottable)
            {
                throw new ArgumentException("A slot can only display elements and texts.", nameof(nodes));
            }
        }

        var previousNodes = GetNodesOfAffectedSlots(nodes);
        foreach (var node in ManualNodes)
        {
            ManualSlots.Remove(node);
        }

        _manualNodes = new WeakList<Node>();
        foreach (var node in nodes)
        {
            var formerSlot = GetManualSlot(node);
            if (formerSlot == this)
            {
                // The same node can be in the list twice. The first place counts.
                continue;
            }

            formerSlot?._manualNodes!.Remove(node);
            ManualSlots.AddOrUpdate(node, this);
            _manualNodes.Add(node);
        }

        // The tree of this slot comes first.
        foreach (var tree in previousNodes)
        {
            ((ManualSlotAssignment)tree.Key.Slots).SignalChangedSlots(tree.Value);
        }
    }

    internal static SlotElement? GetManualSlot(Node node)
    {
        return ManualSlots.TryGetValue(node, out var slot)
            ? slot
            : null;
    }

    // The event follows together with the reports of the mutation observers.
    internal void SignalChange()
    {
        Document.Microtasks.EnqueueSlot(this);
    }

    internal void ReportChange()
    {
        var options = new EventOptions
        {
            Bubbles = true,
        };
        DispatchTrustedEvent(new Event(ChangeType, options));
    }

    private static ImmutableArray<Element> SelectElements(ImmutableArray<Node> nodes)
    {
        var elements = ImmutableArray.CreateBuilder<Element>(nodes.Length);
        foreach (var node in nodes)
        {
            if (node is Element element)
            {
                elements.Add(element);
            }
        }

        return elements.DrainToImmutable();
    }

    private SlotAssignment? FindAssignment()
    {
        return (GetRoot() as ShadowRoot)?.Slots;
    }

    // This slot and the slots that lose a node to it, sorted by their shadow trees.
    private OrderedDictionary<ShadowRoot, Dictionary<SlotElement, ImmutableArray<Node>>> GetNodesOfAffectedSlots(ReadOnlySpan<Node> nodes)
    {
        var slots = new HashSet<SlotElement>
        {
            this,
        };
        foreach (var node in nodes)
        {
            if (GetManualSlot(node) is { } formerSlot)
            {
                slots.Add(formerSlot);
            }
        }

        var trees = new OrderedDictionary<ShadowRoot, Dictionary<SlotElement, ImmutableArray<Node>>>();
        foreach (var slot in slots)
        {
            if (slot.GetRoot() is not ShadowRoot { Slots: ManualSlotAssignment assignment } root)
            {
                continue;
            }

            if (!trees.TryGetValue(root, out var tree))
            {
                tree = [];
                trees.Add(root, tree);
            }

            tree.Add(slot, assignment.GetNodes(slot));
        }

        return trees;
    }
}
