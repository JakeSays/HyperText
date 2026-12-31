namespace HyperText.Dom;

// Moves the ends of all live ranges of a document when its nodes change, as the DOM Standard
// defines. While there are no ranges, this costs nothing.
internal sealed class LiveRanges
{
    private readonly WeakList<DomRange> _ranges = new();

    public void Add(DomRange range)
    {
        _ranges.Add(range);
    }

    public void Remove(DomRange range)
    {
        _ranges.Remove(range);
    }

    // Call this before the nodes are inserted. If the reference is null, they go to the end, where
    // they change nothing.
    public void UpdateBeforeInsertion(ContainerNode parent, Node? reference, int count)
    {
        if (reference is null || _ranges.IsEmpty)
        {
            return;
        }

        var index = -1;
        foreach (var range in _ranges.GetItems())
        {
            if (range.Start.Node != parent && range.End.Node != parent)
            {
                continue;
            }

            // Counting is slow in a large parent, so this only happens for a range that needs the
            // number.
            if (index < 0)
            {
                index = reference.GetIndex();
            }

            range.SetEnds(Shift(range.Start, parent, index, count), Shift(range.End, parent, index, count));
        }
    }

    // Call this while the node still has its parent.
    public void UpdateBeforeRemoval(Node node)
    {
        if (_ranges.IsEmpty)
        {
            return;
        }

        var parent = node.Parent!;
        var index = -1;
        foreach (var range in _ranges.GetItems())
        {
            if (!IsAffected(range.Start, node) && !IsAffected(range.End, node))
            {
                continue;
            }

            if (index < 0)
            {
                index = node.GetIndex();
            }

            range.SetEnds(MoveOut(range.Start, node, parent, index), MoveOut(range.End, node, parent, index));
        }
    }

    public void UpdateAfterTextChange(CharacterData node, int offset, int removedLength, int insertedLength)
    {
        if (_ranges.IsEmpty)
        {
            return;
        }

        foreach (var range in _ranges.GetItems())
        {
            var start = MoveInText(range.Start, node, offset, removedLength, insertedLength);
            var end = MoveInText(range.End, node, offset, removedLength, insertedLength);
            range.SetEnds(start, end);
        }
    }

    // Call this after the second part became the next sibling, and before the first part becomes
    // shorter.
    public void UpdateAfterSplit(Text first, Text second, int offset)
    {
        if (_ranges.IsEmpty)
        {
            return;
        }

        var parent = first.Parent!;
        var secondIndex = second.GetIndex();
        foreach (var range in _ranges.GetItems())
        {
            var start = MoveToSecondPart(range.Start, first, second, offset, parent, secondIndex);
            var end = MoveToSecondPart(range.End, first, second, offset, parent, secondIndex);
            range.SetEnds(start, end);
        }
    }

    // Call this before the text nodes after the target are removed, whose text was appended to it.
    // The offset is the former length of the target, and the last node is the last one of those
    // text nodes.
    public void UpdateBeforeMerge(Text target, int offset, Node last)
    {
        if (_ranges.IsEmpty)
        {
            return;
        }

        var ranges = _ranges.GetItems();
        var parent = target.Parent!;
        var index = target.GetIndex();
        Node source = target;
        while (source != last)
        {
            source = source.NextSibling!;
            index++;
            foreach (var range in ranges)
            {
                var start = MoveToTarget(range.Start, target, offset, source, parent, index);
                var end = MoveToTarget(range.End, target, offset, source, parent, index);
                range.SetEnds(start, end);
            }

            offset += source.GetLength();
        }
    }

    // After nodes moved to another document, the ranges inside of them follow.
    public void MoveToNewDocuments()
    {
        if (_ranges.IsEmpty)
        {
            return;
        }

        foreach (var range in _ranges.GetItems())
        {
            range.FollowDocument();
        }
    }

    private static DomPosition Shift(DomPosition position, ContainerNode parent, int index, int count)
    {
        return position.Node == parent && position.Offset > index
            ? new DomPosition(parent, position.Offset + count)
            : position;
    }

    private static bool IsAffected(DomPosition position, Node node)
    {
        return position.Node == node.Parent || node.Contains(position.Node);
    }

    private static DomPosition MoveOut(DomPosition position, Node node, ContainerNode parent, int index)
    {
        if (node.Contains(position.Node))
        {
            return new DomPosition(parent, index);
        }

        return position.Node == parent && position.Offset > index
            ? new DomPosition(parent, position.Offset - 1)
            : position;
    }

    private static DomPosition MoveInText(DomPosition position, CharacterData node, int offset, int removedLength, int insertedLength)
    {
        if (position.Node != node || position.Offset <= offset)
        {
            return position;
        }

        return position.Offset <= offset + removedLength
            ? new DomPosition(node, offset)
            : new DomPosition(node, position.Offset + insertedLength - removedLength);
    }

    private static DomPosition MoveToSecondPart(DomPosition position, Text first, Text second, int offset, ContainerNode parent, int secondIndex)
    {
        if (position.Node == first && position.Offset > offset)
        {
            return new DomPosition(second, position.Offset - offset);
        }

        // The place directly after the first part moves behind the second one.
        return position.Node == parent && position.Offset == secondIndex
            ? new DomPosition(parent, secondIndex + 1)
            : position;
    }

    private static DomPosition MoveToTarget(DomPosition position, Text target, int offset, Node source, ContainerNode parent, int index)
    {
        if (position.Node == source)
        {
            return new DomPosition(target, offset + position.Offset);
        }

        return position.Node == parent && position.Offset == index
            ? new DomPosition(target, offset)
            : position;
    }
}
