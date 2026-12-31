using System;
using System.Collections.Generic;

namespace HyperText.Dom;

/// <summary>
/// A node, or a string that becomes a text node. Both convert to this type on their own.
/// </summary>
public readonly struct NodeOrText
{
    /// <summary>The node, or null for a string.</summary>
    public Node? Node { get; }

    /// <summary>The string, or null for a node.</summary>
    public string? Text { get; }

    /// <summary>Wraps a node.</summary>
    /// <param name="node">The node.</param>
    public NodeOrText(Node node)
    {
        Node = node;
    }

    /// <summary>Wraps a string.</summary>
    /// <param name="text">The text itself, not markup.</param>
    public NodeOrText(string text)
    {
        Text = text;
    }

    /// <summary>Wraps a node.</summary>
    /// <param name="node">The node.</param>
    public static implicit operator NodeOrText(Node node)
    {
        return new NodeOrText(node);
    }

    /// <summary>Wraps a string.</summary>
    /// <param name="text">The text itself, not markup.</param>
    public static implicit operator NodeOrText(string text)
    {
        return new NodeOrText(text);
    }

    // A single node stays at its place. Several nodes lose their parents here, and their children
    // replace fragments. The standard moves several nodes into a temporary fragment instead. The
    // result is the same tree, but each node would move twice. As in Chromium, a list can therefore
    // contain a doctype, and after an error the nodes lack a parent.
    internal static Node[] Collect(Document document, ReadOnlySpan<NodeOrText> items)
    {
        if (items.Length == 1)
        {
            return [items[0].GetNode(document)];
        }

        var nodes = new List<Node>(items.Length);
        foreach (var item in items)
        {
            var node = item.GetNode(document);
            node.Document.RequireChangeable();
            if (node is DocumentFragment fragment)
            {
                var children = fragment.RemoveAllAllowed();
                fragment.Document.RecordFragmentContent(fragment, children);
                nodes.AddRange(children);
            }
            else
            {
                node.Parent?.RemoveAllowed(node, true);
                nodes.Add(node);
            }
        }

        RemoveRepeatedNodes(nodes);
        return [.. nodes];
    }

    internal Node GetNode(Document document)
    {
        return Node ?? document.CreateText(Text ?? "");
    }

    // The last place of a node counts.
    private static void RemoveRepeatedNodes(List<Node> nodes)
    {
        var differentNodes = new HashSet<Node>(nodes);
        if (differentNodes.Count == nodes.Count)
        {
            return;
        }

        for (var i = nodes.Count; i >= 1; i--)
        {
            if (!differentNodes.Remove(nodes[i - 1]))
            {
                nodes.RemoveAt(i - 1);
            }
        }
    }
}
