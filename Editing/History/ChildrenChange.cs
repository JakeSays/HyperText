using System.Collections.Immutable;
using HyperText.Dom;

namespace HyperText.Editing.History;

// New or removed children of a node. The change keeps the nodes themselves, so later changes of
// them stay possible.
internal sealed class ChildrenChange : EditChange
{
    private const int OverheadSize = 120;
    private const int NodeSize = 200;

    private readonly ContainerNode _parent;
    private readonly ImmutableArray<Node> _nodes;

    // The sibling after the nodes, or null
    private readonly Node? _next;

    private readonly bool _isInsertion;

    public override long Size { get; }

    public ChildrenChange(ContainerNode parent, ImmutableArray<Node> nodes, Node? next, bool isInsertion)
    {
        _parent = parent;
        _nodes = nodes;
        _next = next;
        _isInsertion = isInsertion;
        Size = OverheadSize;

        // Nodes in the document need their memory anyway.
        if (!isInsertion)
        {
            foreach (var node in nodes)
            {
                Size += Measure(node);
            }
        }
    }

    public override void Undo()
    {
        if (_isInsertion)
        {
            Remove();
        }
        else
        {
            Insert();
        }
    }

    public override void Redo()
    {
        if (_isInsertion)
        {
            Insert();
        }
        else
        {
            Remove();
        }
    }

    private void Insert()
    {
        foreach (var node in _nodes)
        {
            _parent.InsertBefore(node, _next);
        }
    }

    private void Remove()
    {
        foreach (var node in _nodes)
        {
            _parent.RemoveChild(node);
        }
    }

    private static long Measure(Node node)
    {
        var size = MeasureSingle(node);
        if (node is ContainerNode container)
        {
            foreach (var descendant in container.Descendants)
            {
                size += MeasureSingle(descendant);
            }
        }

        return size;
    }

    private static long MeasureSingle(Node node)
    {
        return node is CharacterData text
            ? NodeSize + ((long)text.Length * sizeof(char))
            : NodeSize;
    }
}
