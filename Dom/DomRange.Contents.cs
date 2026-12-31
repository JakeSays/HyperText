using System.Collections.Generic;
using HyperText.Dom.CustomElements;

namespace HyperText.Dom;

// The methods that change or copy the content of a range. The standard defines extracting and
// copying recursively. Here they follow the path from the common ancestor to each end, because the
// recursion depth would follow the tree.
public sealed partial class DomRange
{
    /// <summary>
    /// Removes the content of the range. Elements that are only partly inside lose that part and
    /// stay.
    /// </summary>
    public void DeleteContents()
    {
        _start.Node.Document.RequireChangeable();
        if (IsCollapsed)
        {
            return;
        }

        using var operation = ChangeOperation.Begin();
        var start = _start;
        var end = _end;
        if (start.Node == end.Node && start.Node is CharacterData single)
        {
            single.ReplaceText(start.Offset, end.Offset - start.Offset, "");
            return;
        }

        var outermostNodes = FindOutermostNodes(start, end);
        var position = FindPositionAfterRemoval(start, end);
        if (start.Node is CharacterData first)
        {
            first.ReplaceText(start.Offset, first.Length - start.Offset, "");
        }

        foreach (var node in outermostNodes)
        {
            node.Remove();
        }

        if (end.Node is CharacterData last)
        {
            last.ReplaceText(0, end.Offset, "");
        }

        SetEnds(position, position);
    }

    /// <summary>
    /// Moves the content of the range to a new fragment. Elements that are only partly inside are
    /// split: a copy goes to the fragment.
    /// </summary>
    /// <returns>The fragment.</returns>
    /// <exception cref="DomException">The range contains a doctype.</exception>
    public DocumentFragment ExtractContents()
    {
        _start.Node.Document.RequireChangeable();
        return MoveOrCopyContents(true);
    }

    /// <summary>Copies the content of the range to a new fragment.</summary>
    /// <returns>The fragment.</returns>
    /// <exception cref="DomException">The range contains a doctype.</exception>
    public DocumentFragment CloneContents()
    {
        return MoveOrCopyContents(false);
    }

    /// <summary>
    /// Inserts a node at the start of the range. Text is split there if necessary.
    /// </summary>
    /// <param name="node">The node. The children of a fragment are inserted in its place.</param>
    /// <exception cref="DomException">The node cannot be at this place.</exception>
    public void InsertNode(Node node)
    {
        var startText = _start.Node as Text;
        if (_start.Node is Comment or ProcessingInstruction || startText is { Parent: null } || _start.Node == node)
        {
            throw new DomException(DomErrorKind.HierarchyRequest, "A node cannot be inserted at the start of this range.");
        }

        var reference = startText ?? (_start.Node as ContainerNode)?.GetChild(_start.Offset);
        if ((reference?.Parent ?? _start.Node) is not ContainerNode parent)
        {
            throw new DomException(DomErrorKind.HierarchyRequest, "The start of this range is not inside of a node with children.");
        }

        using var operation = ChangeOperation.Begin();
        parent.RequireInsertable(node, reference);
        if (startText is not null)
        {
            reference = startText.SplitText(_start.Offset);
        }

        if (node == reference)
        {
            reference = reference.NextSibling;
        }

        node.Remove();
        var count = node is DocumentFragment
            ? node.GetLength()
            : 1;
        var offset = reference?.GetIndex() ?? parent.GetLength();
        parent.InsertBefore(node, reference);
        if (IsCollapsed)
        {
            SetEnds(_start, new DomPosition(parent, offset + count));
        }
    }

    /// <summary>
    /// Moves the content of the range into a node, and puts that node at the place of the range.
    /// </summary>
    /// <param name="newParent">The node, which loses its own children.</param>
    /// <exception cref="DomException">
    /// An element is only partly inside of the range, or the node cannot be a parent.
    /// </exception>
    public void SurroundContents(Node newParent)
    {
        var ancestor = CommonAncestor;
        if (IsInsideOfElement(_start.Node, ancestor) || IsInsideOfElement(_end.Node, ancestor))
        {
            throw new DomException(DomErrorKind.InvalidState, "An element is only partly inside of the range.");
        }

        if (newParent is Document or DocumentType or DocumentFragment)
        {
            throw new DomException(DomErrorKind.InvalidNodeType, "This kind of node cannot surround the content of a range.");
        }

        using var operation = ChangeOperation.Begin();
        var fragment = ExtractContents();
        var container = newParent as ContainerNode;
        container?.ReplaceChildren();
        InsertNode(newParent);
        if (container is null)
        {
            throw new DomException(DomErrorKind.HierarchyRequest, "This kind of node cannot have children.");
        }

        container.AppendChild(fragment);
        SelectNode(newParent);
    }

    // Whether an element below the common ancestor contains the end of the range. The range then
    // contains only a part of that element.
    private static bool IsInsideOfElement(Node node, Node ancestor)
    {
        return node != ancestor && (node is not Text || node.Parent != ancestor);
    }

    // Where the range is after its content is gone: at the start, but outside of an element that is
    // only partly inside.
    private static DomPosition FindPositionAfterRemoval(DomPosition start, DomPosition end)
    {
        var ancestor = Node.FindCommonAncestor(start.Node, end.Node)!;
        return start.Node == ancestor
            ? start
            : DomPosition.GetAfter(FindChildAround(ancestor, start.Node));
    }

    private static Node FindChildAround(Node ancestor, Node descendant)
    {
        var child = descendant;
        while (child.Parent != ancestor)
        {
            child = child.Parent!;
        }

        return child;
    }

    // The nodes that are completely inside, except for those whose parent is too.
    private static List<Node> FindOutermostNodes(DomPosition start, DomPosition end)
    {
        var endAncestors = new HashSet<Node>();
        for (var ancestor = end.Node; ancestor is not null; ancestor = ancestor.Parent)
        {
            endAncestors.Add(ancestor);
        }

        var nodes = new List<Node>();
        var nodeAfter = GetNodeAt(end);
        var node = GetNodeAt(start);
        while (node is not null && node != nodeAfter)
        {
            if (!endAncestors.Contains(node))
            {
                nodes.Add(node);
                node = node.GetNextSkippingChildren(node.Document);
                continue;
            }

            // Text around the end is only partly inside.
            node = node == end.Node && node is CharacterData
                ? null
                : node.GetNext(node.Document);
        }

        return nodes;
    }

    private DocumentFragment MoveOrCopyContents(bool isMoved)
    {
        using var operation = ChangeOperation.Begin();
        var fragment = _start.Node.Document.CreateFragment();
        fragment.BelongsToTemplate = (_start.Node as ContainerNode ?? _start.Node.Parent) is { BelongsToTemplate: true };
        if (IsCollapsed)
        {
            return fragment;
        }

        var start = _start;
        var end = _end;
        if (start.Node == end.Node && start.Node is CharacterData single)
        {
            fragment.InsertAllowed(MoveOrCopyText(single, start.Offset, end.Offset, isMoved), null);
            return fragment;
        }

        var ancestor = (ContainerNode)Node.FindCommonAncestor(start.Node, end.Node)!;
        var firstPart = start.Node == ancestor
            ? null
            : FindChildAround(ancestor, start.Node);
        var lastPart = end.Node == ancestor
            ? null
            : FindChildAround(ancestor, end.Node);
        var firstInside = firstPart is null
            ? ancestor.GetChild(start.Offset)
            : firstPart.NextSibling;
        var firstAfter = lastPart ?? ancestor.GetChild(end.Offset);
        RequireNoDoctype(firstInside, firstAfter);
        var position = FindPositionAfterRemoval(start, end);

        if (firstPart is not null)
        {
            MoveOrCopyStart(firstPart, start, fragment, isMoved);
        }

        MoveOrCopySiblings(firstInside, firstAfter, fragment, isMoved);
        if (lastPart is not null)
        {
            MoveOrCopyEnd(lastPart, end, fragment, isMoved);
        }

        if (isMoved)
        {
            SetEnds(position, position);
        }

        return fragment;
    }

    private static void RequireNoDoctype(Node? first, Node? end)
    {
        for (var node = first; node is not null && node != end; node = node.NextSibling)
        {
            if (node is DocumentType)
            {
                throw new DomException(DomErrorKind.HierarchyRequest, "A fragment cannot contain a doctype.");
            }
        }
    }

    // Extracts the part of a node that is after the start of the range.
    private static void MoveOrCopyStart(Node top, DomPosition start, ContainerNode target, bool isMoved)
    {
        var path = GetPath(top, start.Node);
        var copies = new List<ContainerNode>(path.Count);
        foreach (var node in path)
        {
            if (node is CharacterData text)
            {
                target.InsertAllowed(MoveOrCopyText(text, start.Offset, text.Length, isMoved), null);
                break;
            }

            var copy = (ContainerNode)node.Clone(false);
            target.InsertAllowed(copy, null);
            copies.Add(copy);
            target = copy;
        }

        for (var i = copies.Count; i >= 1; i--)
        {
            var node = (ContainerNode)path[i - 1];
            var first = i == path.Count
                ? node.GetChild(start.Offset)
                : path[i].NextSibling;
            MoveOrCopySiblings(first, null, copies[i - 1], isMoved);
        }
    }

    // Extracts the part of a node that is before the end of the range.
    private static void MoveOrCopyEnd(Node top, DomPosition end, ContainerNode target, bool isMoved)
    {
        var path = GetPath(top, end.Node);
        for (var i = 0; i < path.Count; i++)
        {
            if (path[i] is CharacterData text)
            {
                target.InsertAllowed(MoveOrCopyText(text, 0, end.Offset, isMoved), null);
                return;
            }

            var node = (ContainerNode)path[i];
            var copy = (ContainerNode)node.Clone(false);
            target.InsertAllowed(copy, null);
            var firstAfter = i + 1 == path.Count
                ? node.GetChild(end.Offset)
                : path[i + 1];
            MoveOrCopySiblings(node.FirstChild, firstAfter, copy, isMoved);
            target = copy;
        }
    }

    private static List<Node> GetPath(Node top, Node bottom)
    {
        var path = new List<Node>();
        for (var node = bottom; node != top; node = node.Parent!)
        {
            path.Add(node);
        }

        path.Add(top);
        path.Reverse();
        return path;
    }

    private static void MoveOrCopySiblings(Node? first, Node? end, ContainerNode target, bool isMoved)
    {
        var node = first;
        while (node is not null && node != end)
        {
            var next = node.NextSibling;
            var item = isMoved
                ? node
                : node.Clone(true);
            target.InsertAllowed(item, null);
            node = next;
        }
    }

    private static CharacterData MoveOrCopyText(CharacterData node, int start, int end, bool isMoved)
    {
        var copy = (CharacterData)node.Clone(false);
        copy.SetDataUnchecked(node.Data[start..end]);
        if (isMoved)
        {
            node.ReplaceText(start, end - start, "");
        }

        return copy;
    }
}
