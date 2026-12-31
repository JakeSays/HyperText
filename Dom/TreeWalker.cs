using System;

namespace HyperText.Dom;

/// <summary>
/// Moves through a subtree in all directions, as if the nodes that its filter leaves out did not
/// exist.
/// </summary>
/// <remarks>
/// Each method returns null if there is nothing in its direction. The current node stays the same
/// then.
/// </remarks>
public sealed class TreeWalker : FilteredTraversal
{
    /// <summary>
    /// The node where the walker is. Setting it can also move the walker out of its root.
    /// </summary>
    public Node Current { get; set; }

    internal TreeWalker(Node root, NodeKinds shown, Func<Node, NodeFilterResult>? filter)
        : base(root, shown, filter)
    {
        Current = root;
    }

    /// <summary>Moves to the closest included ancestor.</summary>
    /// <returns>The new current node, or null.</returns>
    public Node? MoveToParent()
    {
        var node = Current;
        while (node != Root)
        {
            if (node.Parent is not { } parent)
            {
                return null;
            }

            node = parent;
            if (Test(node) is NodeFilterResult.Accept)
            {
                return SetCurrent(node);
            }
        }

        return null;
    }

    /// <summary>Moves to the first included child.</summary>
    /// <returns>The new current node, or null.</returns>
    public Node? MoveToFirstChild()
    {
        return MoveToChild(node => node.FirstChild, node => node.NextSibling);
    }

    /// <summary>Moves to the last included child.</summary>
    /// <returns>The new current node, or null.</returns>
    public Node? MoveToLastChild()
    {
        return MoveToChild(node => node.LastChild, node => node.PreviousSibling);
    }

    /// <summary>Moves to the next included sibling.</summary>
    /// <returns>The new current node, or null.</returns>
    public Node? MoveToNextSibling()
    {
        return MoveToSibling(node => node.FirstChild, node => node.NextSibling);
    }

    /// <summary>Moves to the previous included sibling.</summary>
    /// <returns>The new current node, or null.</returns>
    public Node? MoveToPreviousSibling()
    {
        return MoveToSibling(node => node.LastChild, node => node.PreviousSibling);
    }

    /// <summary>Moves to the previous included node in document order.</summary>
    /// <returns>The new current node, or null.</returns>
    public Node? MovePrevious()
    {
        var node = Current;
        while (node != Root)
        {
            while (node.PreviousSibling is { } sibling)
            {
                node = sibling;
                var result = Test(node);
                while (result is not NodeFilterResult.Reject && node.LastChild is { } child)
                {
                    node = child;
                    result = Test(node);
                }

                if (result is NodeFilterResult.Accept)
                {
                    return SetCurrent(node);
                }
            }

            if (node.Parent is not { } parent)
            {
                return null;
            }

            node = parent;
            if (Test(node) is NodeFilterResult.Accept)
            {
                return SetCurrent(node);
            }
        }

        return null;
    }

    /// <summary>Moves to the next included node in document order.</summary>
    /// <returns>The new current node, or null.</returns>
    public Node? MoveNext()
    {
        var node = Current;
        var result = NodeFilterResult.Accept;
        while (true)
        {
            while (result is not NodeFilterResult.Reject && node.FirstChild is { } child)
            {
                node = child;
                result = Test(node);
                if (result is NodeFilterResult.Accept)
                {
                    return SetCurrent(node);
                }
            }

            if (node.GetNextSkippingChildren(Root) is not { } next)
            {
                return null;
            }

            node = next;
            result = Test(node);
            if (result is NodeFilterResult.Accept)
            {
                return SetCurrent(node);
            }
        }
    }

    // The two functions decide the direction: which child comes first, and which sibling follows.
    private Node? MoveToChild(Func<Node, Node?> getChild, Func<Node, Node?> getSibling)
    {
        var node = getChild(Current);
        while (node is not null)
        {
            var result = Test(node);
            if (result is NodeFilterResult.Accept)
            {
                return SetCurrent(node);
            }

            if (result is NodeFilterResult.Skip && getChild(node) is { } child)
            {
                node = child;
                continue;
            }

            // Skipped nodes count as open, so the next candidate can be a sibling of one of them.
            while (getSibling(node) is null)
            {
                node = node.Parent;
                if (node is null || node == Root || node == Current)
                {
                    return null;
                }
            }

            node = getSibling(node);
        }

        return null;
    }

    private Node? MoveToSibling(Func<Node, Node?> getChild, Func<Node, Node?> getSibling)
    {
        var node = Current;
        while (node != Root)
        {
            var sibling = getSibling(node);
            while (sibling is not null)
            {
                node = sibling;
                var result = Test(node);
                if (result is NodeFilterResult.Accept)
                {
                    return SetCurrent(node);
                }

                sibling = result is NodeFilterResult.Reject
                    ? getSibling(node)
                    : getChild(node) ?? getSibling(node);
            }

            if (node.Parent is not { } parent || parent == Root || Test(parent) is NodeFilterResult.Accept)
            {
                return null;
            }

            node = parent;
        }

        return null;
    }

    private Node SetCurrent(Node node)
    {
        Current = node;
        return node;
    }
}
