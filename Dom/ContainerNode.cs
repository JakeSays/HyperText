using System;
using System.Diagnostics;
using System.Text;
using HyperText.Dom.CustomElements;

namespace HyperText.Dom;

/// <summary>A node that can have children.</summary>
public abstract partial class ContainerNode : Node
{
    private Node? _firstChild;
    private Node? _lastChild;

    /// <summary>The first child, or null if the node is empty.</summary>
    public sealed override Node? FirstChild => _firstChild;

    /// <summary>The last child, or null if the node is empty.</summary>
    public sealed override Node? LastChild => _lastChild;

    /// <summary>The children in order, for use with foreach.</summary>
    public ChildEnumerator Children => new(this);

    /// <summary>All nodes below this one in document order, for use with foreach.</summary>
    public DescendantEnumerator Descendants => new(this);

    /// <summary>The first child that is an element, or null.</summary>
    public Element? FirstElementChild => FirstChild as Element ?? FirstChild?.NextElementSibling;

    /// <summary>The last child that is an element, or null.</summary>
    public Element? LastElementChild => LastChild as Element ?? LastChild?.PreviousElementSibling;

    /// <summary>
    /// All text inside of the node. Comments and processing instructions do not count. Setting the
    /// value replaces the children with one text node, or with nothing if the value is empty. For a
    /// document, the value is null.
    /// </summary>
    public override string? TextContent
    {
        get
        {
            // Most elements in such a call contain a single text node.
            if (_firstChild is Text single && _lastChild == single)
            {
                return single.Data;
            }

            var text = new StringBuilder();
            foreach (var node in Descendants)
            {
                if (node is Text item)
                {
                    text.Append(item.Data);
                }
            }

            return text.ToString();
        }

        set
        {
            Document.RequireChangeable();
            Node[] nodes = string.IsNullOrEmpty(value)
                ? []
                : [Document.CreateText(value)];
            using var operation = ChangeOperation.Begin();
            ReplaceAll(nodes);
        }
    }

    // Where the markup inside of this node finds the definitions of custom elements.
    internal virtual RegistryAssignment ChildRegistry => default;

    // Whether the node belongs to the contents of a template, or left them and does not have
    // another place yet. In browsers, such nodes belong to a separate document that lacks a
    // registry.
    internal bool BelongsToTemplate { get; set; }

    // Documents and shadow roots. An ID refers to an element in the tree below the same scope.
    internal virtual bool IsTreeScope => false;

    // Only tree scopes keep an index, and only after the first search.
    internal virtual ElementIdIndex? IdIndex
    {
        get => null;
        set => throw new InvalidOperationException("The node is not a tree scope.");
    }

    private protected ContainerNode(NodeKind kind, Document? document)
        : base(kind, document)
    {
    }

    /// <summary>Counts the children.</summary>
    /// <returns>The number of children of all kinds.</returns>
    public sealed override int GetLength()
    {
        var count = 0;
        foreach (var child in Children)
        {
            _ = child;
            count++;
        }

        return count;
    }

    // The result is null if there are not that many children.
    internal Node? GetChild(int index)
    {
        var child = _firstChild;
        for (var i = 0; i < index && child is not null; i++)
        {
            child = child.NextSibling;
        }

        return child;
    }

    // The text directly inside of the node. The text of the elements in it does not count.
    internal string GetChildText()
    {
        if (_firstChild is Text single && _lastChild == single)
        {
            return single.Data;
        }

        var text = new StringBuilder();
        foreach (var child in Children)
        {
            if (child is Text item)
            {
                text.Append(item.Data);
            }
        }

        return text.ToString();
    }

    // The contents of templates and shadow trees are not searched.
    internal Element? FindDescendantById(string id)
    {
        foreach (var node in Descendants)
        {
            if (node is Element element && element.Attributes.Id == id)
            {
                return element;
            }
        }

        return null;
    }

    // The unchecked methods are for the parser, which only builds valid trees while nothing
    // observes them.
    internal void AppendChildUnchecked(Node child)
    {
        InsertBeforeUnchecked(child, null);
    }

    // If the reference is null, the child goes to the end.
    internal void InsertBeforeUnchecked(Node child, Node? reference)
    {
        Debug.Assert(child.Parent is null, "The child has to be removed from its parent first.");
        Debug.Assert(child.Document == Document, "The child belongs to another document.");
        Debug.Assert(reference is null || reference.Parent == this, "The reference node is not a child of this node.");

        var previous = reference is null
            ? _lastChild
            : reference.PreviousSibling;
        child.Parent = this;
        child.PreviousSibling = previous;
        child.NextSibling = reference;
        if (previous is null)
        {
            _firstChild = child;
        }
        else
        {
            previous.NextSibling = child;
        }

        if (reference is null)
        {
            _lastChild = child;
        }
        else
        {
            reference.PreviousSibling = child;
        }

        if (BelongsToTemplate)
        {
            (child as ContainerNode)?.BelongsToTemplate = true;
        }
    }

    internal void RemoveChildUnchecked(Node child)
    {
        Debug.Assert(child.Parent == this, "The node to remove is not a child of this node.");

        var previous = child.PreviousSibling;
        var next = child.NextSibling;
        if (previous is null)
        {
            _firstChild = next;
        }
        else
        {
            previous.NextSibling = next;
        }

        if (next is null)
        {
            _lastChild = previous;
        }
        else
        {
            next.PreviousSibling = previous;
        }

        child.Parent = null;
        child.PreviousSibling = null;
        child.NextSibling = null;
    }
}
