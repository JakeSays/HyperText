using System.Collections.Generic;

namespace HyperText.Dom.XPath;

// Sorts nodes of the same tree.
internal static class XPathNodeOrder
{
    // Comparing two nodes can depend on the number of siblings. For more nodes than this, one pass over the tree is better,
    // because its duration is always proportional to the size of the tree.
    private const int MaximumComparedCount = 16;

    public static void Sort(List<Node> nodes)
    {
        if (nodes.Count > MaximumComparedCount)
        {
            SortByTree(nodes);
        }
        else if (nodes.Count > 1)
        {
            nodes.Sort(Compare);
        }
    }

    // The node at the top of the tree. For an attribute, this is the tree of its element.
    public static Node GetRoot(Node node)
    {
        return node is AttributeNode { OwnerElement: { } element }
            ? element.GetRoot()
            : node.GetRoot();
    }

    private static int Compare(Node first, Node second)
    {
        if (first == second)
        {
            return 0;
        }

        return first.ComparePosition(second).HasFlag(TreePositions.Following)
            ? -1
            : 1;
    }

    private static void SortByTree(List<Node> nodes)
    {
        var root = GetRoot(nodes[0]);
        var attributes = new Dictionary<Node, List<Node>>();
        var others = new HashSet<Node>();
        foreach (var node in nodes)
        {
            if (node is not AttributeNode { OwnerElement: { } element })
            {
                others.Add(node);
                continue;
            }

            if (!attributes.TryGetValue(element, out var siblings))
            {
                siblings = [];
                attributes.Add(element, siblings);
            }

            siblings.Add(node);
        }

        var count = nodes.Count;
        nodes.Clear();
        for (var node = root; node is not null && nodes.Count < count; node = node.GetNext(root))
        {
            if (others.Contains(node))
            {
                nodes.Add(node);
            }

            if (attributes.Count > 0 && attributes.TryGetValue(node, out var siblings))
            {
                siblings.Sort(Compare);
                nodes.AddRange(siblings);
            }
        }
    }
}
