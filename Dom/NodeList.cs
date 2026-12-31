using System.Collections;
using System.Collections.Generic;

namespace HyperText.Dom;

/// <summary>A live list of nodes: it always shows the current state of the tree.</summary>
/// <remarks>
/// A loop that adds or removes nodes changes the list at the same time. Copy the list first if this
/// is not intended.
/// </remarks>
public class NodeList : IEnumerable<Node>
{
    private readonly LiveSequence _nodes;

    /// <summary>The number of nodes.</summary>
    public int Count => _nodes.Count;

    /// <summary>Returns a node by its position.</summary>
    /// <param name="index">The position, starting at 0.</param>
    /// <returns>The node, or null if the position is outside of the list.</returns>
    public Node? this[int index] => _nodes.Find(index);

    internal NodeList(LiveSequence nodes)
    {
        _nodes = nodes;
    }

    /// <summary>Lists the nodes. Changes of the tree affect the rest of the loop.</summary>
    /// <returns>An enumerator.</returns>
    public IEnumerator<Node> GetEnumerator()
    {
        for (var i = 0; this[i] is { } node; i++)
        {
            yield return node;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
