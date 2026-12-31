using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

// The usual kind of assignment: each child of the host goes to the first slot with the name in its
// slot attribute.
internal sealed class NamedSlotAssignment : SlotAssignment
{
    private readonly Dictionary<string, Group> _groups = new(StringComparer.Ordinal);

    // Whether the lists of nodes are complete. Every change of the children makes them invalid.
    private bool _hasNodeLists;

    public NamedSlotAssignment(ShadowRoot root)
        : base(root)
    {
        foreach (var node in root.Descendants)
        {
            if (node is SlotElement slot)
            {
                var group = GetGroup(slot.NameAttribute);
                group.SlotCount++;
                group.First ??= slot;
            }
        }

        foreach (var child in Host.Children)
        {
            if (child.IsSlottable)
            {
                GetGroup(GetSlotName(child)).NodeCount++;
            }
        }
    }

    public override SlotElement? FindSlot(Node node)
    {
        return _groups.TryGetValue(GetSlotName(node), out var group)
            ? group.First
            : null;
    }

    public override ImmutableArray<Node> GetNodes(SlotElement slot)
    {
        if (!HasNodes(slot))
        {
            return [];
        }

        if (!_hasNodeLists)
        {
            CreateNodeLists();
        }

        return _groups[slot.NameAttribute].Nodes;
    }

    public override bool HasNodes(SlotElement slot)
    {
        return _groups.TryGetValue(slot.NameAttribute, out var group) && group.First == slot && group.NodeCount > 0;
    }

    public override void AddNode(Node node)
    {
        AddNode(GetSlotName(node));
    }

    public override void RemoveNode(Node node)
    {
        RemoveNode(GetSlotName(node));
    }

    // The slot attribute of a child has a new value.
    public void RenameNode(string oldName, string newName)
    {
        RemoveNode(oldName);
        AddNode(newName);
    }

    public override void AddSlots(Node addedRoot)
    {
        // Only the first new slot of each name can become the first one of the whole tree.
        var candidates = new Dictionary<Group, SlotElement>();
        for (var node = addedRoot; node is not null; node = node.GetNext(addedRoot))
        {
            if (node is SlotElement slot)
            {
                var group = GetGroup(slot.NameAttribute);
                group.SlotCount++;
                candidates.TryAdd(group, slot);
            }
        }

        SignalInOrder(ChooseFirstSlots(candidates));
    }

    public override void RemoveSlots(ReadOnlySpan<Node> removedRoots)
    {
        // For each removed node, the slots that were the first ones with their name.
        var removedSlots = new List<List<SlotElement>>();
        var removedSlotsByGroup = new Dictionary<Group, Queue<SlotElement>>();

        // The former order of the tree. The first slot of a group was removed, so all others were
        // behind it.
        var order = new Dictionary<SlotElement, int>();
        foreach (var removedRoot in removedRoots)
        {
            var slots = new List<SlotElement>();
            var visitedGroups = new HashSet<Group>();
            for (var node = removedRoot; node is not null; node = node.GetNext(removedRoot))
            {
                if (node is not SlotElement slot)
                {
                    continue;
                }

                var group = GetGroup(slot.NameAttribute);
                group.SlotCount--;
                if (!visitedGroups.Add(group) || (group.First != slot && !removedSlotsByGroup.ContainsKey(group)))
                {
                    continue;
                }

                slots.Add(slot);
                order.Add(slot, order.Count);
                if (!removedSlotsByGroup.TryGetValue(group, out var queue))
                {
                    queue = new Queue<SlotElement>();
                    removedSlotsByGroup.Add(group, queue);
                }

                queue.Enqueue(slot);
            }

            removedSlots.Add(slots);
        }

        if (removedSlotsByGroup.Count == 0)
        {
            return;
        }

        Group[] groups = [.. removedSlotsByGroup.Keys];
        var remainingSlots = FindFirstSlots(groups);
        foreach (var slot in remainingSlots.Values)
        {
            order.Add(slot, order.Count);
        }

        // The nodes leave the tree one after another. So a slot that is removed later can get nodes
        // for a moment, and this counts as a change too.
        foreach (var slots in removedSlots)
        {
            var gainingSlots = new List<SlotElement>();
            foreach (var slot in slots)
            {
                var group = _groups[slot.NameAttribute];
                var queue = removedSlotsByGroup[group];
                queue.Dequeue();
                group.First = queue.TryPeek(out var next)
                    ? next
                    : remainingSlots.GetValueOrDefault(group);
                if (group.First is not null && group.NodeCount > 0)
                {
                    gainingSlots.Add(group.First);
                }
            }

            gainingSlots.Sort((first, second) => order[first].CompareTo(order[second]));
            foreach (var slot in gainingSlots)
            {
                slot.SignalChange();
            }

            foreach (var slot in slots)
            {
                if (_groups[slot.NameAttribute].NodeCount > 0)
                {
                    slot.SignalChange();
                }
            }
        }

        foreach (var group in groups)
        {
            RemoveIfUnused(group);
        }
    }

    // The name attribute of a slot has a new value.
    public void RenameSlot(SlotElement slot, string oldName)
    {
        var changedSlots = new HashSet<SlotElement>();
        var oldGroup = GetGroup(oldName);
        oldGroup.SlotCount--;
        if (oldGroup.First == slot)
        {
            oldGroup.First = FindFirstSlots([oldGroup]).GetValueOrDefault(oldGroup);
            if (oldGroup.NodeCount > 0)
            {
                changedSlots.Add(slot);
                if (oldGroup.First is not null)
                {
                    changedSlots.Add(oldGroup.First);
                }
            }
        }

        RemoveIfUnused(oldGroup);
        var newGroup = GetGroup(slot.NameAttribute);
        newGroup.SlotCount++;
        var candidates = new Dictionary<Group, SlotElement>
        {
            [newGroup] = slot,
        };
        changedSlots.UnionWith(ChooseFirstSlots(candidates));
        SignalInOrder(changedSlots);
    }

    private static string GetSlotName(Node node)
    {
        return (node as Element)?.SlotName ?? "";
    }

    private Group GetGroup(string name)
    {
        if (!_groups.TryGetValue(name, out var group))
        {
            group = new Group(name);
            _groups.Add(name, group);
        }

        return group;
    }

    private void AddNode(string name)
    {
        _hasNodeLists = false;
        var group = GetGroup(name);
        group.NodeCount++;
        group.First?.SignalChange();
    }

    private void RemoveNode(string name)
    {
        _hasNodeLists = false;
        var group = GetGroup(name);
        group.NodeCount--;
        group.First?.SignalChange();
        RemoveIfUnused(group);
    }

    // Each candidate replaces the first slot of its group if it is in front of that one. The result
    // contains all slots that get or lose nodes this way.
    private HashSet<SlotElement> ChooseFirstSlots(Dictionary<Group, SlotElement> candidates)
    {
        var changedSlots = new HashSet<SlotElement>();
        var rivals = new HashSet<SlotElement>();
        foreach (var candidate in candidates)
        {
            if (candidate.Key.First is { } first)
            {
                rivals.Add(first);
                rivals.Add(candidate.Value);
            }
            else
            {
                SetFirst(candidate.Key, candidate.Value, changedSlots);
            }
        }

        if (rivals.Count == 0)
        {
            return changedSlots;
        }

        // One pass through the tree decides about all groups. The first rival of each group is the
        // winner.
        var openGroupCount = rivals.Count / 2;
        foreach (var node in Root.Descendants)
        {
            if (node is not SlotElement slot || !rivals.Contains(slot))
            {
                continue;
            }

            var group = _groups[slot.NameAttribute];
            var candidate = candidates[group];
            rivals.Remove(candidate);
            rivals.Remove(group.First!);
            if (slot == candidate)
            {
                SetFirst(group, candidate, changedSlots);
            }

            openGroupCount--;
            if (openGroupCount == 0)
            {
                break;
            }
        }

        return changedSlots;
    }

    private static void SetFirst(Group group, SlotElement slot, HashSet<SlotElement> changedSlots)
    {
        if (group.NodeCount > 0)
        {
            changedSlots.Add(slot);
            if (group.First is not null)
            {
                changedSlots.Add(group.First);
            }
        }

        group.First = slot;
    }

    // The result is in the order of the tree. A group is missing if the tree does not contain a
    // slot for it anymore.
    private OrderedDictionary<Group, SlotElement> FindFirstSlots(ReadOnlySpan<Group> groups)
    {
        var slots = new OrderedDictionary<Group, SlotElement>();
        var openGroups = new HashSet<Group>();
        foreach (var group in groups)
        {
            if (group.SlotCount > 0)
            {
                openGroups.Add(group);
            }
        }

        if (openGroups.Count == 0)
        {
            return slots;
        }

        foreach (var node in Root.Descendants)
        {
            if (node is SlotElement slot && _groups.TryGetValue(slot.NameAttribute, out var group) && openGroups.Remove(group))
            {
                slots.Add(group, slot);
                if (openGroups.Count == 0)
                {
                    break;
                }
            }
        }

        return slots;
    }

    private void CreateNodeLists()
    {
        var lists = new Dictionary<Group, ImmutableArray<Node>.Builder>();
        foreach (var child in Host.Children)
        {
            if (!child.IsSlottable)
            {
                continue;
            }

            var group = _groups[GetSlotName(child)];
            if (!lists.TryGetValue(group, out var list))
            {
                list = ImmutableArray.CreateBuilder<Node>(group.NodeCount);
                lists.Add(group, list);
            }

            list.Add(child);
        }

        foreach (var list in lists)
        {
            list.Key.Nodes = list.Value.DrainToImmutable();
        }

        _hasNodeLists = true;
    }

    // Slots that come and go must not fill the memory.
    private void RemoveIfUnused(Group group)
    {
        if (group is { NodeCount: 0, SlotCount: 0 })
        {
            _groups.Remove(group.Name);
        }
    }

    // Everything that has the same name.
    private sealed class Group
    {
        public string Name { get; }

        public int SlotCount { get; set; }

        // The slot that shows the nodes.
        public SlotElement? First { get; set; }

        public int NodeCount { get; set; }

        public ImmutableArray<Node> Nodes { get; set; } = [];

        public Group(string name)
        {
            Name = name;
        }
    }
}
