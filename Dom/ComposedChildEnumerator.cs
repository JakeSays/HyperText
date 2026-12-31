using System.Collections.Immutable;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

/// <summary>
/// Goes over the nodes that are displayed inside of a node, for use with foreach.
/// </summary>
public struct ComposedChildEnumerator
{
    // The nodes of a slot. In all other cases, the nodes are siblings.
    private readonly ImmutableArray<Node> _assignedNodes;
    private int _index;
    private Node? _next;

    /// <summary>The current node.</summary>
    public Node Current { get; private set; }

    internal ComposedChildEnumerator(Node parent)
    {
        Current = parent;
        _assignedNodes = (parent as SlotElement)?.AssignedNodes ?? [];
        _next = parent is Element { ShadowRoot: { } shadowRoot }
            ? shadowRoot.FirstChild
            : parent.FirstChild;
    }

    /// <summary>Returns a copy that starts at the beginning, for use with foreach.</summary>
    /// <returns>The copy.</returns>
    public readonly ComposedChildEnumerator GetEnumerator()
    {
        return this;
    }

    /// <summary>Goes to the next node.</summary>
    /// <returns>False after the last one.</returns>
    public bool MoveNext()
    {
        if (!_assignedNodes.IsEmpty)
        {
            if (_index == _assignedNodes.Length)
            {
                return false;
            }

            Current = _assignedNodes[_index];
            _index++;
            return true;
        }

        if (_next is null)
        {
            return false;
        }

        Current = _next;
        _next = _next.NextSibling;
        return true;
    }
}
