namespace HyperText.Dom;

/// <summary>
/// Lets foreach go over all nodes below a container in document order and allocates nothing. The
/// loop must not remove the current node.
/// </summary>
public struct DescendantEnumerator
{
    private readonly ContainerNode _root;
    private Node? _current;

    /// <summary>
    /// The current node. The value is only valid after <see cref="MoveNext" /> returned true.
    /// </summary>
    public readonly Node Current => _current!;

    internal DescendantEnumerator(ContainerNode root)
    {
        _root = root;
        _current = root;
    }

    /// <summary>Returns the enumerator itself, because foreach calls this method first.</summary>
    /// <returns>A copy of this enumerator.</returns>
    public readonly DescendantEnumerator GetEnumerator()
    {
        return this;
    }

    /// <summary>Moves to the next node in document order.</summary>
    /// <returns>False after the last node below the container.</returns>
    public bool MoveNext()
    {
        _current = _current?.GetNext(_root);
        return _current is not null;
    }
}
