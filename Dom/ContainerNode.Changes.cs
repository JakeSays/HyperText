using System;
using HyperText.Dom.CustomElements;

namespace HyperText.Dom;

// The operations that change the children, with all rules and effects of the DOM Standard.
public abstract partial class ContainerNode
{
    /// <summary>
    /// Adds a node after the last child. If the node has another place already, it moves.
    /// </summary>
    /// <typeparam name="TNode">The type of the node.</typeparam>
    /// <param name="node">The node. The children of a fragment are inserted in its place.</param>
    /// <returns>The same node.</returns>
    /// <exception cref="DomException">The node cannot be there.</exception>
    public TNode AppendChild<TNode>(TNode node)
        where TNode : Node
    {
        return InsertBefore(node, null);
    }

    /// <summary>
    /// Inserts a node before one of the children. If the node has another place already, it moves.
    /// </summary>
    /// <typeparam name="TNode">The type of the node.</typeparam>
    /// <param name="node">The node. The children of a fragment are inserted in its place.</param>
    /// <param name="reference">The child after the new one, or null to insert at the end.</param>
    /// <returns>The same node.</returns>
    /// <exception cref="DomException">The node cannot be there.</exception>
    public TNode InsertBefore<TNode>(TNode node, Node? reference)
        where TNode : Node
    {
        Document.RequireChangeable();
        node.Document.RequireChangeable();
        RequireInsertable(node, reference);
        if (reference is null && IsNewNode(node) && Document.IsUnobserved)
        {
            // A program that creates a tree spends a large part of its time here.
            Document.PrepareInsertion(node, BelongsToTemplate);
            InsertBeforeUnchecked(node, null);
            Document.CountInsertion();
            return node;
        }

        using var operation = ChangeOperation.Begin();
        InsertAllowed(node, reference);
        return node;
    }

    /// <summary>
    /// Checks whether <see cref="InsertBefore" /> is possible, for example for dropped content.
    /// </summary>
    /// <param name="node">The node to insert.</param>
    /// <param name="reference">The child after the new one, or null to insert at the end.</param>
    /// <returns>True if the node can be there.</returns>
    public bool CanInsertBefore(Node node, Node? reference)
    {
        return InsertionRules.FindError(this, node, reference, null) is null;
    }

    /// <summary>
    /// Moves a node inside the same tree and keeps its state, such as the focus.
    /// </summary>
    /// <param name="node">An element or a text, comment or processing instruction.</param>
    /// <param name="reference">
    /// The child after the new one, or null to move the node to the end.
    /// </param>
    /// <exception cref="DomException">
    /// The node cannot be there, or it is in another tree.
    /// </exception>
    public void MoveBefore(Node node, Node? reference)
    {
        Document.RequireChangeable();
        if (InsertionRules.FindMoveError(this, node, reference) is { } error)
        {
            throw InsertionRules.CreateException(error);
        }

        // Two nodes outside any tree can only be the same one, and that contains itself.
        var next = reference == node
            ? node.NextSibling
            : reference;
        using var operation = ChangeOperation.Begin();
        Document.BeginMove();
        try
        {
            node.Parent!.RemoveAllowed(node, true);
            InsertDetached([node], next, true);
        }
        finally
        {
            Document.EndMove();
        }
    }

    /// <summary>Removes one of the children.</summary>
    /// <typeparam name="TNode">The type of the node.</typeparam>
    /// <param name="child">The child.</param>
    /// <returns>The same node, which lacks a parent now.</returns>
    /// <exception cref="DomException">The node is not a child of this one.</exception>
    public TNode RemoveChild<TNode>(TNode child)
        where TNode : Node
    {
        Document.RequireChangeable();
        if (child.Parent != this)
        {
            throw InsertionRules.CreateException(InsertionError.ReferenceIsNotAChild);
        }

        using var operation = ChangeOperation.Begin();
        RemoveAllowed(child, true);
        return child;
    }

    /// <summary>Puts a node in place of one of the children.</summary>
    /// <typeparam name="TNode">The type of the old child.</typeparam>
    /// <param name="node">
    /// The new node. The children of a fragment are inserted in its place.
    /// </param>
    /// <param name="child">The old child.</param>
    /// <returns>The old child, which lacks a parent now.</returns>
    /// <exception cref="DomException">
    /// The new node cannot be there, or the old one is not a child of this node.
    /// </exception>
    public TNode ReplaceChild<TNode>(Node node, TNode child)
        where TNode : Node
    {
        Document.RequireChangeable();
        node.Document.RequireChangeable();
        if (InsertionRules.FindError(this, node, null, child) is { } error)
        {
            throw InsertionRules.CreateException(error);
        }

        using var operation = ChangeOperation.Begin();
        var next = child.NextSibling == node
            ? node.NextSibling
            : child.NextSibling;
        var previous = child.PreviousSibling;
        RemoveAllowed(child, false);
        if (node is DocumentFragment fragment)
        {
            var nodes = fragment.RemoveAllAllowed();
            Document.RecordFragmentContent(fragment, nodes);
            InsertDetached(nodes, next, false);
            Document.RecordTreeChange(this, nodes, [child], previous, next);
            return child;
        }

        node.Parent?.RemoveAllowed(node, true);
        InsertDetached([node], next, false);
        Document.RecordTreeChange(this, [node], [child], previous, next);
        return child;
    }

    /// <summary>Adds nodes or text after the last child.</summary>
    /// <param name="items">What to insert.</param>
    /// <exception cref="DomException">One of the nodes cannot be there.</exception>
    public void Append(params ReadOnlySpan<NodeOrText> items)
    {
        Document.RequireChangeable();
        using var operation = ChangeOperation.Begin();
        var nodes = NodeOrText.Collect(Document, items);
        InsertNodes(nodes, null);
    }

    /// <summary>Adds nodes or text before the first child.</summary>
    /// <param name="items">What to insert.</param>
    /// <exception cref="DomException">One of the nodes cannot be there.</exception>
    public void Prepend(params ReadOnlySpan<NodeOrText> items)
    {
        Document.RequireChangeable();
        using var operation = ChangeOperation.Begin();
        var nodes = NodeOrText.Collect(Document, items);
        InsertNodes(nodes, _firstChild);
    }

    /// <summary>Removes all children and inserts nodes or text in their place.</summary>
    /// <param name="items">What to insert. If this is empty, the node loses its children.</param>
    /// <exception cref="DomException">One of the nodes cannot be there.</exception>
    public void ReplaceChildren(params ReadOnlySpan<NodeOrText> items)
    {
        Document.RequireChangeable();
        using var operation = ChangeOperation.Begin();
        var nodes = NodeOrText.Collect(Document, items);
        if (InsertionRules.FindError(this, nodes, null, null) is { } error)
        {
            throw InsertionRules.CreateException(error);
        }

        ReplaceAll(nodes);
    }

    // For the nodes that NodeOrText.Collect returned.
    internal void InsertNodes(Node[] nodes, Node? reference)
    {
        if (nodes is [var node])
        {
            InsertBefore(node, reference);
            return;
        }

        if (InsertionRules.FindError(this, nodes, reference, null) is { } error)
        {
            throw InsertionRules.CreateException(error);
        }

        InsertDetached(nodes, reference, true);
    }

    internal void ReplaceWithNodes(Node child, Node[] nodes)
    {
        if (nodes is [var node])
        {
            ReplaceChild(node, child);
            return;
        }

        if (InsertionRules.FindError(this, nodes, null, child) is { } error)
        {
            throw InsertionRules.CreateException(error);
        }

        var previous = child.PreviousSibling;
        var next = child.NextSibling;
        RemoveAllowed(child, false);
        InsertDetached(nodes, next, false);
        Document.RecordTreeChange(this, nodes, [child], previous, next);
    }

    internal void RequireInsertable(Node node, Node? reference)
    {
        if (InsertionRules.FindError(this, node, reference, null) is { } error)
        {
            throw InsertionRules.CreateException(error);
        }
    }

    // For a node that is known to be possible at this place.
    internal void InsertAllowed(Node node, Node? reference)
    {
        var next = reference == node
            ? node.NextSibling
            : reference;
        if (node is DocumentFragment fragment)
        {
            var nodes = fragment.RemoveAllAllowed();
            Document.RecordFragmentContent(fragment, nodes);
            InsertDetached(nodes, next, true);
            return;
        }

        node.Parent?.RemoveAllowed(node, true);
        InsertDetached([node], next, true);
    }

    internal void RemoveAllowed(Node child, bool isRecorded)
    {
        var previous = child.PreviousSibling;
        var next = child.NextSibling;
        Document.PrepareSlots(this);
        Document.PrepareRemoval(child, Document.FindIdIndex(this));
        RemoveChildUnchecked(child);
        Document.CompleteRemoval(this, [child], previous, next);
        if (isRecorded)
        {
            Document.RecordTreeChange(this, [], [child], previous, next);
        }
    }

    // The standard calls this "replace all".
    private protected void ReplaceAll(Node[] nodes)
    {
        var removedNodes = RemoveAllAllowed();
        var addedNodes = nodes;
        if (nodes is [DocumentFragment fragment])
        {
            addedNodes = fragment.RemoveAllAllowed();
            Document.RecordFragmentContent(fragment, addedNodes);
        }
        else if (nodes is [{ Parent: { } parent } node])
        {
            parent.RemoveAllowed(node, true);
        }

        InsertDetached(addedNodes, null, false);
        if (addedNodes.Length > 0 || removedNodes.Length > 0)
        {
            Document.RecordTreeChange(this, addedNodes, removedNodes, null, null);
        }
    }

    // The caller decides how this appears in the records of mutation observers.
    internal Node[] RemoveAllAllowed()
    {
        if (_firstChild is null)
        {
            return [];
        }

        Document.PrepareSlots(this);
        var index = Document.FindIdIndex(this);
        var nodes = new Node[GetLength()];
        for (var i = 0; i < nodes.Length; i++)
        {
            var child = _firstChild;
            nodes[i] = child;
            Document.PrepareRemoval(child, index);
            RemoveChildUnchecked(child);
        }

        Document.CompleteRemoval(this, nodes, null, null);
        return nodes;
    }

    private bool IsNewNode(Node node)
    {
        return node.Parent is null && node.Document == Document && node is not DocumentFragment;
    }

    // The nodes lack a parent already.
    private void InsertDetached(ReadOnlySpan<Node> nodes, Node? reference, bool isRecorded)
    {
        if (nodes.IsEmpty)
        {
            return;
        }

        Document.PrepareSlots(this);
        Document.Ranges.UpdateBeforeInsertion(this, reference, nodes.Length);
        var previous = reference is null
            ? _lastChild
            : reference.PreviousSibling;
        foreach (var node in nodes)
        {
            Document.PrepareInsertion(node, BelongsToTemplate);
            InsertBeforeUnchecked(node, reference);
        }

        Document.CompleteInsertion(this, nodes);
        if (isRecorded)
        {
            Document.RecordTreeChange(this, nodes, [], previous, reference);
        }
    }
}
