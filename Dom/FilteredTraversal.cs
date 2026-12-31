using System;

namespace HyperText.Dom;

/// <summary>
/// What <see cref="NodeIterator" /> and <see cref="TreeWalker" /> have in common.
/// </summary>
public abstract class FilteredTraversal
{
    private bool _isFiltering;

    /// <summary>The node that contains all results. It can be a result itself.</summary>
    public Node Root { get; }

    /// <summary>The kinds of nodes that are included.</summary>
    public NodeKinds Shown { get; }

    /// <summary>Decides about each node of these kinds, or null to include all of them.</summary>
    public Func<Node, NodeFilterResult>? Filter { get; }

    private protected FilteredTraversal(Node root, NodeKinds shown, Func<Node, NodeFilterResult>? filter)
    {
        Root = root;
        Shown = shown;
        Filter = filter;
    }

    private protected NodeFilterResult Test(Node node)
    {
        if (_isFiltering)
        {
            throw new DomException(DomErrorKind.InvalidState, "A filter must not use the object that it filters for.");
        }

        if ((Shown & GetKinds(node.Kind)) is NodeKinds.None)
        {
            return NodeFilterResult.Skip;
        }

        if (Filter is null)
        {
            return NodeFilterResult.Accept;
        }

        _isFiltering = true;
        try
        {
            return Filter(node);
        }
        finally
        {
            _isFiltering = false;
        }
    }

    private static NodeKinds GetKinds(NodeKind kind)
    {
        return kind switch
        {
            NodeKind.Element => NodeKinds.Element,
            NodeKind.Attribute => NodeKinds.Attribute,
            NodeKind.Text => NodeKinds.Text,
            NodeKind.CDataSection => NodeKinds.CDataSection,
            NodeKind.ProcessingInstruction => NodeKinds.ProcessingInstruction,
            NodeKind.Comment => NodeKinds.Comment,
            NodeKind.Document => NodeKinds.Document,
            NodeKind.DocumentType => NodeKinds.DocumentType,
            NodeKind.DocumentFragment => NodeKinds.DocumentFragment,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind of node is not defined."),
        };
    }
}
