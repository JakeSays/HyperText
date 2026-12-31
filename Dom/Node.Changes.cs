using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

// The operations that change a node or its place, and those that copy and compare whole subtrees.
public abstract partial class Node
{
    /// <summary>
    /// Removes the node from its parent. If the parent is missing, nothing happens.
    /// </summary>
    public void Remove()
    {
        Document.RequireChangeable();
        using var operation = ChangeOperation.Begin();
        Parent?.RemoveAllowed(this, true);
    }

    /// <summary>
    /// Inserts nodes or text before this node. If the parent is missing, nothing happens.
    /// </summary>
    /// <param name="items">What to insert.</param>
    /// <exception cref="DomException">One of the nodes cannot be there.</exception>
    public void Before(params ReadOnlySpan<NodeOrText> items)
    {
        Document.RequireChangeable();
        if (Parent is not { } parent)
        {
            return;
        }

        var previous = PreviousSibling;
        while (previous is not null && IsAmong(previous, items))
        {
            previous = previous.PreviousSibling;
        }

        using var operation = ChangeOperation.Begin();
        var nodes = NodeOrText.Collect(Document, items);
        var reference = previous is null
            ? parent.FirstChild
            : previous.NextSibling;
        parent.InsertNodes(nodes, reference);
    }

    /// <summary>
    /// Inserts nodes or text after this node. If the parent is missing, nothing happens.
    /// </summary>
    /// <param name="items">What to insert.</param>
    /// <exception cref="DomException">One of the nodes cannot be there.</exception>
    public void After(params ReadOnlySpan<NodeOrText> items)
    {
        Document.RequireChangeable();
        if (Parent is not { } parent)
        {
            return;
        }

        using var operation = ChangeOperation.Begin();
        var next = FindNextSiblingExcept(items);
        var nodes = NodeOrText.Collect(Document, items);
        parent.InsertNodes(nodes, next);
    }

    /// <summary>
    /// Puts nodes or text in place of this node. If the parent is missing, nothing happens.
    /// </summary>
    /// <param name="items">What to insert, which can include this node.</param>
    /// <exception cref="DomException">One of the nodes cannot be there.</exception>
    public void ReplaceWith(params ReadOnlySpan<NodeOrText> items)
    {
        Document.RequireChangeable();
        if (Parent is not { } parent)
        {
            return;
        }

        using var operation = ChangeOperation.Begin();
        var next = FindNextSiblingExcept(items);
        var nodes = NodeOrText.Collect(Document, items);

        // If the node itself is one of the items, it lacks a parent now.
        if (Parent == parent)
        {
            parent.ReplaceWithNodes(this, nodes);
        }
        else
        {
            parent.InsertNodes(nodes, next);
        }
    }

    /// <summary>
    /// Joins neighboring text nodes everywhere below this node, and removes empty ones. The text
    /// stays the same.
    /// </summary>
    public void Normalize()
    {
        Document.RequireChangeable();
        var node = GetNext(this);
        while (node is not null)
        {
            if (node is not Text text || node is CDataSection)
            {
                node = node.GetNext(this);
                continue;
            }

            if (text.Length == 0)
            {
                node = node.GetNextSkippingChildren(this);
                text.Remove();
                continue;
            }

            JoinNextTexts(text);
            node = node.GetNextSkippingChildren(this);
        }
    }

    /// <summary>
    /// Copies the node. The copy belongs to the same document, but is not inside of any tree.
    /// </summary>
    /// <param name="includesDescendants">Whether everything below the node is copied too.</param>
    /// <returns>The copy, which is of the same kind.</returns>
    /// <exception cref="DomException">
    /// The node is a shadow root, which is only copied together with its element.
    /// </exception>
    public Node Clone(bool includesDescendants)
    {
        if (this is ShadowRoot)
        {
            throw new DomException(DomErrorKind.NotSupported, "A shadow root can only be copied together with its element.");
        }

        using var operation = ChangeOperation.Begin();
        return CloneInto(Document, includesDescendants, null);
    }

    /// <summary>Compares two nodes and everything below them.</summary>
    /// <param name="other">The node to compare with, or null.</param>
    /// <returns>
    /// True if the kind, the name, the value, the attributes and the children are equal.
    /// </returns>
    public bool IsEqualTo(Node? other)
    {
        if (other is null)
        {
            return false;
        }

        var first = this;
        var second = other;
        while (first.HasEqualContent(second))
        {
            if (first.FirstChild is not null && second.FirstChild is not null)
            {
                first = first.FirstChild;
                second = second.FirstChild;
                continue;
            }

            if (first.FirstChild is not null || second.FirstChild is not null)
            {
                return false;
            }

            while (first != this && first.NextSibling is null && second.NextSibling is null)
            {
                first = first.Parent!;
                second = second.Parent!;
            }

            if (first == this)
            {
                return true;
            }

            if (first.NextSibling is null || second.NextSibling is null)
            {
                return false;
            }

            first = first.NextSibling;
            second = second.NextSibling;
        }

        return false;
    }

    // An import has a registry for the copies of elements that lack one. If this is null, the
    // copies lack one too.
    internal Node CloneInto(Document document, bool includesDescendants, RegistryAssignment? registry)
    {
        var copy = CloneAlone(document);
        var copyDocument = copy.Document;
        var pending = new Stack<KeyValuePair<Node, Node>>();
        if (copy is ContainerNode container)
        {
            container.BelongsToTemplate = registry is null && this is ContainerNode { BelongsToTemplate: true };
        }

        // Most documents do not use any registry.
        var usesRegistries = Document.UsesRegistries || copyDocument.UsesRegistries;
        RegistryCopier? copier = usesRegistries
            ? new RegistryCopier(registry)
            : null;
        if (this is Element element)
        {
            copier?.AssignRegistry(element, (Element)copy);
        }

        QueueInvisibleContent(this, copy, includesDescendants, pending);
        if (includesDescendants)
        {
            CloneDescendants(this, copy, copyDocument, pending, copier);
        }

        // A shadow tree belongs to its element, so all of it is copied even if the children of the
        // element are not. If it lacks a registry, the copies in it lack one too. This is also true
        // for the contents of a template.
        RegistryCopier? invisibleCopier = usesRegistries
            ? new RegistryCopier(null)
            : null;
        while (pending.TryPop(out var pair))
        {
            if (usesRegistries && pair.Key is ShadowRoot shadowRoot)
            {
                RegistryCopier.AssignRegistry(shadowRoot, (ShadowRoot)pair.Value);
            }

            CloneDescendants(pair.Key, pair.Value, copyDocument, pending, invisibleCopier);
        }

        if (Document.HasShadowRoots)
        {
            NewSlots.ReportCopies(copy);
        }

        return copy;
    }

    // Copies everything except for the children.
    private protected abstract Node CloneAlone(Document document);

    // Compares everything except for the children.
    private protected virtual bool HasEqualContent(Node other)
    {
        return Kind == other.Kind;
    }

    private static void CloneDescendants(Node source, Node target, Document document, Stack<KeyValuePair<Node, Node>> pending, RegistryCopier? copier)
    {
        var node = source;
        var copy = target;
        while (true)
        {
            var parentCopy = copy;
            if (node.FirstChild is not null)
            {
                node = node.FirstChild;
            }
            else
            {
                while (node != source && node.NextSibling is null)
                {
                    node = node.Parent!;
                    copy = copy.Parent!;
                }

                if (node == source)
                {
                    return;
                }

                node = node.NextSibling!;
                parentCopy = copy.Parent!;
            }

            copy = node.CloneAlone(document);
            ((ContainerNode)parentCopy).AppendChildUnchecked(copy);
            if (copier is { } registries && node is Element element)
            {
                registries.AssignRegistry(element, (Element)copy);
            }

            QueueInvisibleContent(node, copy, true, pending);
        }
    }

    // A template and a shadow tree have nodes that are not among the children.
    private static void QueueInvisibleContent(Node source, Node copy, bool includesDescendants, Stack<KeyValuePair<Node, Node>> pending)
    {
        if (includesDescendants && source is TemplateElement template)
        {
            pending.Push(new KeyValuePair<Node, Node>(template.Contents, ((TemplateElement)copy).Contents));
        }

        if (source is Element { ShadowRoot: { Options.IsClonable: true } shadowRoot })
        {
            var shadowCopy = ((Element)copy).AttachShadowUnchecked(shadowRoot.Options, shadowRoot.IsDeclarative);
            pending.Push(new KeyValuePair<Node, Node>(shadowRoot, shadowCopy));
        }
    }

    private static bool IsAmong(Node node, ReadOnlySpan<NodeOrText> items)
    {
        foreach (var item in items)
        {
            if (item.Node == node)
            {
                return true;
            }
        }

        return false;
    }

    private static void JoinNextTexts(Text text)
    {
        if (text.NextSibling is not Text || text.NextSibling is CDataSection)
        {
            return;
        }

        var data = new StringBuilder();
        var last = text;
        while (last.NextSibling is Text next and not CDataSection)
        {
            data.Append(next.Data);
            last = next;
        }

        var length = text.Length;
        text.ReplaceText(length, 0, data.ToString());
        text.Document.Ranges.UpdateBeforeMerge(text, length, last);

        while (text.NextSibling is Text and not CDataSection)
        {
            text.NextSibling.Remove();
        }
    }

    private Node? FindNextSiblingExcept(ReadOnlySpan<NodeOrText> items)
    {
        var next = NextSibling;
        while (next is not null && IsAmong(next, items))
        {
            next = next.NextSibling;
        }

        return next;
    }
}
