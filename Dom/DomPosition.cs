using System;

namespace HyperText.Dom;

/// <summary>
/// A place in a tree: between two characters of a text, or between two children of another node.
/// </summary>
public readonly struct DomPosition : IEquatable<DomPosition>, IComparable<DomPosition>
{
    /// <summary>The node that contains the place.</summary>
    public Node Node { get; }

    /// <summary>
    /// The number of characters or children before the place. Characters are UTF-16 code units.
    /// </summary>
    public int Offset { get; }

    // For a place that is known to exist. Counting the children of a node can be slow.
    internal DomPosition(Node node, int offset)
    {
        Node = node;
        Offset = offset;
    }

    /// <summary>Creates a position.</summary>
    /// <param name="node">The node that contains the place.</param>
    /// <param name="offset">The number of characters or children before the place.</param>
    /// <returns>The position.</returns>
    /// <exception cref="DomException">
    /// The node is a doctype, or the offset is outside of the node.
    /// </exception>
    public static DomPosition Create(Node node, int offset)
    {
        if (node is DocumentType)
        {
            throw new DomException(DomErrorKind.InvalidNodeType, "A doctype does not contain positions.");
        }

        if (offset < 0 || offset > node.GetLength())
        {
            throw new DomException(DomErrorKind.IndexSize, $"The offset {offset} is outside of the node.");
        }

        return new DomPosition(node, offset);
    }

    /// <summary>Returns the place directly before a node.</summary>
    /// <param name="node">The node, which needs a parent.</param>
    /// <returns>A position in the parent.</returns>
    /// <exception cref="DomException">The node is not inside of another one.</exception>
    public static DomPosition GetBefore(Node node)
    {
        var parent = GetParent(node);
        return new DomPosition(parent, node.GetIndex());
    }

    /// <summary>Returns the place directly after a node.</summary>
    /// <param name="node">The node, which needs a parent.</param>
    /// <returns>A position in the parent.</returns>
    /// <exception cref="DomException">The node is not inside of another one.</exception>
    public static DomPosition GetAfter(Node node)
    {
        var parent = GetParent(node);
        return new DomPosition(parent, node.GetIndex() + 1);
    }

    /// <summary>Compares two positions of the same tree in document order.</summary>
    /// <param name="other">The other position.</param>
    /// <returns>
    /// A negative number if this position is earlier, zero if both are equal, and otherwise a
    /// positive number.
    /// </returns>
    /// <exception cref="DomException">The positions are in different trees.</exception>
    public int CompareTo(DomPosition other)
    {
        if (Node == other.Node)
        {
            return Offset.CompareTo(other.Offset);
        }

        var positions = Node.ComparePosition(other.Node);
        if (positions.HasFlag(TreePositions.Disconnected))
        {
            throw new DomException(DomErrorKind.WrongDocument, "The positions are in different trees.");
        }

        if (positions.HasFlag(TreePositions.ContainedBy))
        {
            return Offset > GetChildAround(Node, other.Node).GetIndex()
                ? 1
                : -1;
        }

        if (positions.HasFlag(TreePositions.Contains))
        {
            return other.Offset > GetChildAround(other.Node, Node).GetIndex()
                ? -1
                : 1;
        }

        return positions.HasFlag(TreePositions.Following)
            ? -1
            : 1;
    }

    /// <summary>Compares the node and the offset.</summary>
    /// <param name="other">The position to compare with.</param>
    /// <returns>True if both are equal.</returns>
    public bool Equals(DomPosition other)
    {
        return Node == other.Node && Offset == other.Offset;
    }

    /// <summary>Compares the node and the offset.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal <see cref="DomPosition" />.</returns>
    public override bool Equals(object? other)
    {
        return other is DomPosition position && Equals(position);
    }

    /// <summary>Computes a hash code from the node and the offset.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Node, Offset);
    }

    /// <summary>Describes the position for a debugger.</summary>
    /// <returns>The node and the offset.</returns>
    public override string ToString()
    {
        return $"{Node}, {Offset}";
    }

    /// <summary>Compares the node and the offset.</summary>
    /// <param name="first">The first position.</param>
    /// <param name="second">The second position.</param>
    /// <returns>True if both are equal.</returns>
    public static bool operator ==(DomPosition first, DomPosition second)
    {
        return first.Equals(second);
    }

    /// <summary>Compares the node and the offset.</summary>
    /// <param name="first">The first position.</param>
    /// <param name="second">The second position.</param>
    /// <returns>True if they are different.</returns>
    public static bool operator !=(DomPosition first, DomPosition second)
    {
        return !first.Equals(second);
    }

    private static ContainerNode GetParent(Node node)
    {
        return node.Parent ?? throw new DomException(DomErrorKind.InvalidNodeType, "The node is not inside of another one.");
    }

    private static Node GetChildAround(Node ancestor, Node descendant)
    {
        var child = descendant;
        while (child.Parent != ancestor)
        {
            child = child.Parent!;
        }

        return child;
    }
}
