using System.Collections.Immutable;

namespace HyperText.Dom;

/// <summary>One change that a <see cref="MutationObserver" /> learns about.</summary>
public sealed class MutationRecord
{
    /// <summary>What changed.</summary>
    public MutationKind Kind { get; }

    /// <summary>The node that changed.</summary>
    public Node Target { get; }

    /// <summary>The new children.</summary>
    public ImmutableArray<Node> AddedNodes { get; }

    /// <summary>The former children.</summary>
    public ImmutableArray<Node> RemovedNodes { get; }

    /// <summary>The sibling before the added or removed nodes, or null.</summary>
    public Node? PreviousSibling { get; }

    /// <summary>The sibling after the added or removed nodes, or null.</summary>
    public Node? NextSibling { get; }

    /// <summary>The attribute that changed, or null for another kind of change.</summary>
    public AttributeName? AttributeName { get; }

    /// <summary>
    /// The former text or attribute value. It is null if the observer did not request it, or if the
    /// attribute is new.
    /// </summary>
    public string? OldValue { get; }

    internal MutationRecord(
        MutationKind kind,
        Node target,
        ImmutableArray<Node> addedNodes,
        ImmutableArray<Node> removedNodes,
        Node? previousSibling,
        Node? nextSibling,
        AttributeName? attributeName,
        string? oldValue)
    {
        Kind = kind;
        Target = target;
        AddedNodes = addedNodes;
        RemovedNodes = removedNodes;
        PreviousSibling = previousSibling;
        NextSibling = nextSibling;
        AttributeName = attributeName;
        OldValue = oldValue;
    }
}
