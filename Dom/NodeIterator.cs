using System;

namespace HyperText.Dom;

/// <summary>
/// Goes through a subtree in document order, forward and backward. If its current node is removed
/// from the tree, it continues at the closest remaining place.
/// </summary>
public sealed class NodeIterator : FilteredTraversal
{
    private Document _document;

    /// <summary>
    /// The last result, or the closest node if that one was removed. At first, this is the root.
    /// </summary>
    public Node ReferenceNode { get; private set; }

    /// <summary>
    /// Whether the current place is before <see cref="ReferenceNode" />, and not after it.
    /// </summary>
    public bool IsBeforeReferenceNode { get; private set; } = true;

    internal NodeIterator(Node root, NodeKinds shown, Func<Node, NodeFilterResult>? filter)
        : base(root, shown, filter)
    {
        ReferenceNode = root;
        _document = root.Document;
        _document.NodeIterators.Add(this);
    }

    /// <summary>Moves to the next node.</summary>
    /// <returns>The node, or null at the end. The place does not change then.</returns>
    public Node? MoveNext()
    {
        var node = ReferenceNode;
        var isBefore = IsBeforeReferenceNode;
        while (true)
        {
            if (!isBefore)
            {
                if (node.GetNext(Root) is not { } next)
                {
                    return null;
                }

                node = next;
            }

            isBefore = false;
            if (Test(node) is NodeFilterResult.Accept)
            {
                return SetPlace(node, false);
            }
        }
    }

    /// <summary>Moves to the previous node.</summary>
    /// <returns>The node, or null at the start. The place does not change then.</returns>
    public Node? MovePrevious()
    {
        var node = ReferenceNode;
        var isBefore = IsBeforeReferenceNode;
        while (true)
        {
            if (isBefore)
            {
                if (node.GetPrevious(Root) is not { } previous)
                {
                    return null;
                }

                node = previous;
            }

            isBefore = true;
            if (Test(node) is NodeFilterResult.Accept)
            {
                return SetPlace(node, true);
            }
        }
    }

    // The node still has its parent.
    internal void UpdateBeforeRemoval(Node node)
    {
        if (!node.Contains(ReferenceNode) || node.Contains(Root))
        {
            return;
        }

        if (IsBeforeReferenceNode)
        {
            if (node.GetNextSkippingChildren(Root) is { } next)
            {
                ReferenceNode = next;
                return;
            }

            IsBeforeReferenceNode = false;
        }

        ReferenceNode = node.GetPrevious(Root)!;
    }

    // After the root moved to another document, that one has to report the removed nodes.
    internal void FollowDocument()
    {
        if (_document != Root.Document)
        {
            _document.NodeIterators.Remove(this);
            _document = Root.Document;
            _document.NodeIterators.Add(this);
        }
    }

    private Node SetPlace(Node node, bool isBefore)
    {
        ReferenceNode = node;
        IsBeforeReferenceNode = isBefore;
        return node;
    }
}
