using System.Runtime.CompilerServices;
using HyperText.Dom.Events;

namespace HyperText.Dom;

/// <summary>A node of a document tree.</summary>
public abstract partial class Node : EventTarget
{
    /// <summary>The kind of node, for code that switches on it.</summary>
    public NodeKind Kind { get; }

    /// <summary>
    /// The document that this node belongs to, even while the node is outside its tree. A
    /// document is its own document.
    /// </summary>
    public Document Document { get; internal set; }

    /// <summary>
    /// What relative URIs refer to: the URI in the first <c>base</c> element of the document, or
    /// the URI of the document itself.
    /// </summary>
    public string BaseUri => Document.GetBaseUri().Href;

    /// <summary>The node that contains this one, or null for a node outside any tree.</summary>
    public ContainerNode? Parent { get; internal set; }

    /// <summary>The node before this one in the same parent, or null for the first child.</summary>
    public Node? PreviousSibling { get; internal set; }

    /// <summary>The node after this one in the same parent, or null for the last child.</summary>
    public Node? NextSibling { get; internal set; }

    /// <summary>The first child, or null if the node is empty or can only be a leaf.</summary>
    public virtual Node? FirstChild => null;

    /// <summary>The last child, or null if the node is empty or can only be a leaf.</summary>
    public virtual Node? LastChild => null;

    /// <summary>
    /// The element that contains this node, or null if the parent is not an element.
    /// </summary>
    public Element? ParentElement => Parent as Element;

    /// <summary>The closest sibling before this node that is an element, or null.</summary>
    public Element? PreviousElementSibling
    {
        get
        {
            var sibling = PreviousSibling;
            while (sibling is not null and not Element)
            {
                sibling = sibling.PreviousSibling;
            }

            return (Element?)sibling;
        }
    }

    /// <summary>The closest sibling after this node that is an element, or null.</summary>
    public Element? NextElementSibling
    {
        get
        {
            var sibling = NextSibling;
            while (sibling is not null and not Element)
            {
                sibling = sibling.NextSibling;
            }

            return (Element?)sibling;
        }
    }

    /// <summary>
    /// A live list of the children. For a loop, the <c>Children</c> of a container are faster.
    /// </summary>
    public NodeList ChildNodes => CollectionCache.GetCollection(this, new CollectionKey(CollectionKind.ChildNodes), () =>
    {
        LiveSequence nodes = this is ContainerNode container
            ? new ChildSequence(container, _ => true)
            : new EmptySequence(Document);
        return new NodeList(nodes);
    });

    /// <summary>Whether the node has any children.</summary>
    public bool HasChildren => FirstChild is not null;

    /// <summary>
    /// Whether the node is in the tree of a document. Shadow trees count as a part of it.
    /// </summary>
    public bool IsConnected => GetRootWithHosts() is Document;

    /// <summary>
    /// The name that the DOM Standard defines for this kind of node, such as <c>#text</c>. For an
    /// HTML element, this is its name in uppercase letters.
    /// </summary>
    public abstract string NodeName { get; }

    /// <summary>
    /// The text of a text node, a comment, a processing instruction or an attribute. For others,
    /// this is null.
    /// </summary>
    /// <remarks>Setting the value does nothing for the other kinds.</remarks>
    public virtual string? NodeValue
    {
        get => null;
        set
        {
        }
    }

    /// <summary>
    /// All text inside the node, or null for a document and a doctype. Setting the value
    /// replaces the children with text.
    /// </summary>
    public virtual string? TextContent
    {
        get => NodeValue;
        set => NodeValue = value;
    }

    /// <summary>
    /// Any object that an application connects with the node, such as the part of a source that
    /// the node comes from.
    /// </summary>
    /// <remarks>
    /// The library does not use the value, and setting it is not a change of the document. Markup
    /// does not contain it, and a copy of the node starts with null.
    /// </remarks>
    public object? UserData { get; set; }

    internal NodeRenderingData? RenderingData { get; set; }

    private protected Node(NodeKind kind, Document? document)
    {
        Kind = kind;
        // Only a document passes null, because it belongs to itself.
        Document = document ?? (Document)this;
    }

    /// <summary>Finds the top of the tree that contains this node.</summary>
    /// <returns>
    /// The document, the fragment, the shadow root or the topmost element. For a node outside
    /// any tree, this is the node itself.
    /// </returns>
    public Node GetRoot()
    {
        var root = this;
        while (root.Parent is { } parent)
        {
            root = parent;
        }

        return root;
    }

    /// <summary>
    /// Finds the top of the tree that contains this node, and leaves shadow trees on the way.
    /// </summary>
    /// <returns>As <see cref="GetRoot" />, but never a shadow root.</returns>
    public Node GetRootWithHosts()
    {
        var root = GetRoot();
        while (root is ShadowRoot { Host: { } host })
        {
            root = host.GetRoot();
        }

        return root;
    }

    /// <summary>Counts the siblings before this node.</summary>
    /// <returns>The position among the children of the parent, starting at 0.</returns>
    public int GetIndex()
    {
        var index = 0;
        var sibling = PreviousSibling;
        while (sibling is not null)
        {
            index++;
            sibling = sibling.PreviousSibling;
        }

        return index;
    }

    /// <summary>
    /// Counts the places inside the node where a <see cref="DomPosition" /> can be.
    /// </summary>
    /// <returns>
    /// The number of children, or of characters. For a doctype and an attribute, this is 0.
    /// </returns>
    public virtual int GetLength()
    {
        return 0;
    }

    /// <summary>Checks whether another node is inside this one.</summary>
    /// <param name="other">The other node, or null.</param>
    /// <returns>
    /// True for the node itself and everything below it. The contents of templates and shadow trees
    /// are not.
    /// </returns>
    public bool Contains(Node? other)
    {
        // A leaf only contains itself. This saves the way to the root.
        if (other == this || FirstChild is null)
        {
            return other == this;
        }

        var current = other;
        while (current is not null && current != this)
        {
            current = current.Parent;
        }

        return current is not null;
    }

    /// <summary>Finds out where another node is, seen from this one.</summary>
    /// <param name="other">The other node.</param>
    /// <returns>The position of the other node.</returns>
    public TreePositions ComparePosition(Node other)
    {
        if (other == this)
        {
            return TreePositions.Same;
        }

        // An attribute is at the place of its element, in front of the children.
        var node = this is AttributeNode { OwnerElement: var ownElement }
            ? ownElement
            : this;
        var otherNode = other is AttributeNode { OwnerElement: var otherElement }
            ? otherElement
            : other;
        if (node is null || otherNode is null || FindCommonAncestor(node, otherNode) is not { } ancestor)
        {
            var isEarlier = RuntimeHelpers.GetHashCode(other.GetRoot()) < RuntimeHelpers.GetHashCode(GetRoot());
            var order = isEarlier
                ? TreePositions.Preceding
                : TreePositions.Following;
            return TreePositions.Disconnected | TreePositions.ImplementationSpecific | order;
        }

        if (node == otherNode && this is AttributeNode && other is AttributeNode otherAttribute)
        {
            return ((Element)node).Attributes.IsBefore(otherAttribute.Name, ((AttributeNode)this).Name)
                ? TreePositions.ImplementationSpecific | TreePositions.Preceding
                : TreePositions.ImplementationSpecific | TreePositions.Following;
        }

        if ((ancestor == otherNode && other is not AttributeNode && node != otherNode) || (node == otherNode && this is AttributeNode))
        {
            return TreePositions.Contains | TreePositions.Preceding;
        }

        if ((ancestor == node && this is not AttributeNode && node != otherNode) || (node == otherNode && other is AttributeNode))
        {
            return TreePositions.ContainedBy | TreePositions.Following;
        }

        return IsBefore(otherNode, node, ancestor)
            ? TreePositions.Preceding
            : TreePositions.Following;
    }

    /// <summary>
    /// Finds the next node in document order: a parent comes before its children.
    /// </summary>
    /// <param name="subtree">The root of the tree part to stay in.</param>
    /// <returns>The next node, or null after the last node of the subtree.</returns>
    public Node? GetNext(Node subtree)
    {
        return FirstChild ?? GetNextSkippingChildren(subtree);
    }

    /// <summary>Finds the next node in document order that is not below this one.</summary>
    /// <param name="subtree">The root of the tree part to stay in.</param>
    /// <returns>The next node, or null after the last node of the subtree.</returns>
    public Node? GetNextSkippingChildren(Node subtree)
    {
        var current = this;
        while (current is not null && current != subtree)
        {
            if (current.NextSibling is not null)
            {
                return current.NextSibling;
            }

            current = current.Parent;
        }

        return null;
    }

    /// <summary>
    /// Finds the previous node in document order: a parent comes before its children.
    /// </summary>
    /// <param name="subtree">
    /// The root of the tree part to stay in. The search can end at this node itself.
    /// </param>
    /// <returns>The previous node, or null before the root of the subtree.</returns>
    public Node? GetPrevious(Node subtree)
    {
        if (this == subtree)
        {
            return null;
        }

        if (PreviousSibling is null)
        {
            return Parent;
        }

        var current = PreviousSibling;
        while (current.LastChild is not null)
        {
            current = current.LastChild;
        }

        return current;
    }

    /// <summary>Describes the node for a debugger.</summary>
    /// <returns>The value of <see cref="NodeName" />.</returns>
    public override string ToString()
    {
        return NodeName;
    }

    // The result can be one of the two nodes. It is null if they are in different trees.
    internal static Node? FindCommonAncestor(Node first, Node second)
    {
        var firstDepth = first.CountAncestors();
        var secondDepth = second.CountAncestors();
        var firstAncestor = first;
        var secondAncestor = second;
        for (var i = secondDepth; i < firstDepth; i++)
        {
            firstAncestor = firstAncestor!.Parent;
        }

        for (var i = firstDepth; i < secondDepth; i++)
        {
            secondAncestor = secondAncestor!.Parent;
        }

        while (firstAncestor != secondAncestor)
        {
            firstAncestor = firstAncestor!.Parent;
            secondAncestor = secondAncestor!.Parent;
        }

        return firstAncestor;
    }

    private int CountAncestors()
    {
        var count = 0;
        var ancestor = Parent;
        while (ancestor is not null)
        {
            count++;
            ancestor = ancestor.Parent;
        }

        return count;
    }

    // Neither node contains the other one, and the ancestor contains both. An attribute can also
    // belong to the ancestor.
    private static bool IsBefore(Node first, Node second, Node ancestor)
    {
        if (first == ancestor || second == ancestor)
        {
            return first == ancestor;
        }

        while (first.Parent != ancestor)
        {
            first = first.Parent!;
        }

        while (second.Parent != ancestor)
        {
            second = second.Parent!;
        }

        // Searching in both directions at once keeps this short for two nodes that are close
        // together.
        var next = first.NextSibling;
        var previous = first.PreviousSibling;
        while (next is not null && previous is not null && next != second && previous != second)
        {
            next = next.NextSibling;
            previous = previous.PreviousSibling;
        }

        if (next == second || previous == second)
        {
            return next == second;
        }

        // One direction is at its end, so the node is in the other one.
        return next is not null;
    }
}
