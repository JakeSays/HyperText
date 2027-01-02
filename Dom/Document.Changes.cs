using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;
using HyperText.Dom.Selection;

namespace HyperText.Dom;

// What a document does when any of its nodes changes: it updates ranges, notifies its observers and
// creates the records of mutation observers.
public sealed partial class Document
{
    private ImmutableArray<DocumentObserver> _observers = [];
    private bool _isNotifying;

    /// <summary>Counts the changes of all nodes that belong to this document.</summary>
    /// <remarks>
    /// Code that keeps a result can compare this number to find out whether the result is out of
    /// date.
    /// </remarks>
    public long ChangeCount { get; private set; }

    /// <summary>What the user has selected.</summary>
    public DomSelection Selection => field ??= new DomSelection(this);

    internal LiveRanges Ranges { get; } = new();

    internal WeakList<NodeIterator> NodeIterators { get; } = new();

    // Stays true after the last observer is gone, which only costs a little time.
    internal bool HasMutationObservers { get; set; }

    // Whether the parser connected any field with a form that is not around it.
    internal bool HasParserForms { get; set; }

    // Whether nothing in the document depends on new nodes, as long as they are after all other
    // children of their parent. Live ranges do not change in this case.
    internal bool IsUnobserved => _observers.IsEmpty
        && !HasMutationObservers
        && !UsesRegistries
        && !HasShadowRoots
        && !HasIdIndexes
        && !HasRadioButtons
        && !HasSelects
        && !HasDetails;

    /// <summary>Adds an observer. It learns about every change from now on.</summary>
    /// <param name="observer">The observer.</param>
    public void AddObserver(DocumentObserver observer)
    {
        _observers = _observers.Add(observer);
    }

    /// <summary>Removes an observer.</summary>
    /// <param name="observer">The observer.</param>
    public void RemoveObserver(DocumentObserver observer)
    {
        _observers = _observers.Remove(observer);
    }

    internal bool HasObserver<TObserver>()
        where TObserver : DocumentObserver
    {
        foreach (var observer in _observers)
        {
            if (observer is TObserver)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates a live range at the start of the document.</summary>
    /// <returns>The range.</returns>
    public DomRange CreateRange()
    {
        return new DomRange(this);
    }

    /// <summary>Creates an iterator over a subtree.</summary>
    /// <param name="root">The node that contains all results.</param>
    /// <param name="shown">The kinds of nodes to include.</param>
    /// <param name="filter">
    /// Decides about each node of these kinds, or null to include all of them.
    /// </param>
    /// <returns>The iterator, whose first result can be the root.</returns>
    public NodeIterator CreateNodeIterator(Node root, NodeKinds shown = NodeKinds.All, Func<Node, NodeFilterResult>? filter = null)
    {
        return new NodeIterator(root, shown, filter);
    }

    /// <summary>Creates a walker for a subtree.</summary>
    /// <param name="root">The node that the walker does not leave.</param>
    /// <param name="shown">The kinds of nodes to include.</param>
    /// <param name="filter">
    /// Decides about each node of these kinds, or null to include all of them.
    /// </param>
    /// <returns>The walker, which starts at the root.</returns>
    public TreeWalker CreateTreeWalker(Node root, NodeKinds shown = NodeKinds.All, Func<Node, NodeFilterResult>? filter = null)
    {
        return new TreeWalker(root, shown, filter);
    }

    /// <summary>
    /// Copies a node from any document. The copy belongs to this one, but is not inside its
    /// tree.
    /// </summary>
    /// <param name="node">The node, which stays as it is.</param>
    /// <param name="includesDescendants">Whether everything below the node is copied too.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="DomException">The node is a document or a shadow root.</exception>
    public Node ImportNode(Node node, bool includesDescendants)
    {
        if (node.Kind is NodeKind.Document || node is ShadowRoot)
        {
            throw new DomException(DomErrorKind.NotSupported, "A document or a shadow root cannot be imported.");
        }

        // An element that lacks a registry, for example from a template, gets the one of this
        // document.
        using var operation = ChangeOperation.Begin();
        return node.CloneInto(this, includesDescendants, default(RegistryAssignment));
    }

    /// <summary>
    /// Removes a node and everything below it from its document, so that it belongs to this one.
    /// </summary>
    /// <typeparam name="TNode">The type of the node.</typeparam>
    /// <param name="node">The node, which loses its parent.</param>
    /// <returns>The same node.</returns>
    /// <exception cref="DomException">The node is a document or a shadow root.</exception>
    public TNode AdoptNode<TNode>(TNode node)
        where TNode : Node
    {
        RequireChangeable();
        node.Document.RequireChangeable();
        if (node.Kind is NodeKind.Document)
        {
            throw new DomException(DomErrorKind.NotSupported, "A document cannot belong to another one.");
        }

        if (node is ShadowRoot)
        {
            throw new DomException(DomErrorKind.HierarchyRequest, "A shadow root cannot leave its element.");
        }

        // The contents of a template stay with it.
        if (node is DocumentFragment { Host: not null })
        {
            return node;
        }

        using var operation = ChangeOperation.Begin();
        node.Remove();
        PrepareInsertion(node, false);
        return node;
    }

    // After a change inside a notice, the other observers would see the events in the wrong
    // order.
    internal void RequireChangeable()
    {
        if (_isNotifying)
        {
            throw new InvalidOperationException("An observer must not change the document while it handles a notice.");
        }
    }

    // The node lacks a parent, and its new place can be in the contents of a template.
    internal void PrepareInsertion(Node node, bool belongsToTemplate)
    {
        if (node.Document != this)
        {
            ChangeDocument(node, belongsToTemplate);
        }
        else if (node is ContainerNode container && container.BelongsToTemplate != belongsToTemplate)
        {
            MoveAcrossTemplate(container, belongsToTemplate);
        }
    }

    // Everything that belongs to the node follows, also shadow trees and the contents of templates.
    private void ChangeDocument(Node node, bool belongsToTemplate)
    {
        var oldDocument = node.Document;
        var pending = new Stack<Node>();
        pending.Push(node);
        while (pending.TryPop(out var root))
        {
            foreach (var item in new NodesWithShadows(root))
            {
                var registry = oldDocument.UsesRegistries
                    ? ChooseNextRegistry(item)
                    : default;
                item.Document = this;
                if (item is ContainerNode container)
                {
                    // The other roots are the contents of the templates in the subtree.
                    container.BelongsToTemplate = belongsToTemplate || root != node;
                }

                if (item is Element element)
                {
                    element.MoveAttributeNodes(this);
                }

                if (item is TemplateElement template)
                {
                    pending.Push(template.Contents);
                }

                if (oldDocument.UsesRegistries)
                {
                    AssignRegistry(item, registry);
                    UpdateCustomElementAfterAdoption(item, oldDocument);
                }
            }
        }

        UsesRegistries |= oldDocument.UsesRegistries;

        oldDocument.Ranges.MoveToNewDocuments();
        foreach (var iterator in oldDocument.NodeIterators.GetItems())
        {
            iterator.FollowDocument();
        }

        HasShadowRoots |= oldDocument.HasShadowRoots;
        HasIdIndexes |= oldDocument.HasIdIndexes;
        HasMutationObservers |= oldDocument.HasMutationObservers;
        HasParserForms |= oldDocument.HasParserForms;
        HasRadioButtons |= oldDocument.HasRadioButtons;
        HasSelects |= oldDocument.HasSelects;
        HasDetails |= oldDocument.HasDetails;
    }

    // The node still has its parent. The index belongs to the tree that contains it.
    internal void PrepareRemoval(Node node, ElementIdIndex? index)
    {
        Ranges.UpdateBeforeRemoval(node);
        if (!NodeIterators.IsEmpty)
        {
            foreach (var iterator in NodeIterators.GetItems())
            {
                iterator.UpdateBeforeRemoval(node);
            }
        }

        index?.RemoveSubtree(node);
    }

    internal void CompleteRemoval(ContainerNode parent, ReadOnlySpan<Node> nodes, Node? previous, Node? next)
    {
        ChangeCount++;
        UpdateSlotsAfterRemoval(parent, nodes);
        if (HasParserForms)
        {
            foreach (var node in nodes)
            {
                Element.EndParserForms(node);
            }
        }

        if (HasMutationObservers)
        {
            foreach (var node in nodes)
            {
                RegisteredObserver.FollowRemovedNode(node, parent);
            }
        }

        if (!_observers.IsEmpty)
        {
            _isNotifying = true;
            try
            {
                foreach (var observer in _observers)
                {
                    observer.NotifyNodesRemoved(parent, nodes, previous, next);
                }
            }
            finally
            {
                _isNotifying = false;
            }
        }

        UpdateStateAfterRemoval(parent, nodes);
        UpdateCustomElementsAfterRemoval(parent, nodes);
    }

    // For an insertion that nothing depends on.
    internal void CountInsertion()
    {
        ChangeCount++;
    }

    internal void CompleteInsertion(ContainerNode parent, ReadOnlySpan<Node> nodes)
    {
        ChangeCount++;
        UpdateSlotsAfterInsertion(parent, nodes);
        if (FindIdIndex(parent) is { } index)
        {
            foreach (var node in nodes)
            {
                index.AddSubtree(node);
            }
        }

        if (!_observers.IsEmpty)
        {
            _isNotifying = true;
            try
            {
                foreach (var observer in _observers)
                {
                    observer.NotifyNodesInserted(parent, nodes[0], nodes[^1]);
                }
            }
            finally
            {
                _isNotifying = false;
            }
        }

        UpdateStateAfterInsertion(parent, nodes);
        UpdateCustomElementsAfterInsertion(parent, nodes);
    }

    internal void CompleteStateChange(Element element)
    {
        ChangeCount++;
        if (_observers.IsEmpty)
        {
            return;
        }

        _isNotifying = true;
        try
        {
            foreach (var observer in _observers)
            {
                observer.NotifyStateChanged(element);
            }
        }
        finally
        {
            _isNotifying = false;
        }
    }

    internal void CompleteTextChange(CharacterData node, int offset, string removedText, int insertedLength)
    {
        ChangeCount++;
        if (_observers.IsEmpty)
        {
            return;
        }

        _isNotifying = true;
        try
        {
            foreach (var observer in _observers)
            {
                observer.NotifyTextChanged(node, offset, removedText, insertedLength);
            }
        }
        finally
        {
            _isNotifying = false;
        }
    }

    internal void CompleteAttributeChange(Element element, AttributeSet previous)
    {
        ChangeCount++;
        UpdateSlotsAfterAttributeChange(element, previous);
        if (element.Attributes.Id != previous.Id && FindIdIndex(element) is { } index)
        {
            index.ChangeId(element, previous.Id, element.Attributes.Id);
        }

        if (_observers.IsEmpty)
        {
            return;
        }

        _isNotifying = true;
        try
        {
            foreach (var observer in _observers)
            {
                observer.NotifyAttributesChanged(element, previous);
            }
        }
        finally
        {
            _isNotifying = false;
        }
    }

    internal void CompleteShadowRoot(Element host)
    {
        ChangeCount++;
        if (_observers.IsEmpty)
        {
            return;
        }

        _isNotifying = true;
        try
        {
            foreach (var observer in _observers)
            {
                observer.NotifyShadowRootAttached(host);
            }
        }
        finally
        {
            _isNotifying = false;
        }
    }

    // The index of the tree that contains the node, if a search has created one.
    internal ElementIdIndex? FindIdIndex(Node node)
    {
        return HasIdIndexes
            ? (node.GetRoot() as ContainerNode)?.IdIndex
            : null;
    }

    internal void RecordTreeChange(ContainerNode target, ReadOnlySpan<Node> addedNodes, ReadOnlySpan<Node> removedNodes, Node? previous, Node? next)
    {
        if (HasMutationObservers)
        {
            RegisteredObserver.RecordTreeChange(target, addedNodes, removedNodes, previous, next);
        }
    }

    internal void RecordFragmentContent(DocumentFragment fragment, ReadOnlySpan<Node> nodes)
    {
        if (!nodes.IsEmpty)
        {
            RecordTreeChange(fragment, [], nodes, null, null);
        }
    }
}
