namespace HyperText.Dom;

/// <summary>
/// Lets foreach go over children and allocates nothing. The loop must not remove the current child.
/// </summary>
public struct ChildEnumerator
{
    private readonly ContainerNode _parent;
    private Node? _current;
    private bool _isStarted;

    /// <summary>
    /// The current child. The value is only valid after <see cref="MoveNext" /> returned true.
    /// </summary>
    public readonly Node Current => _current!;

    internal ChildEnumerator(ContainerNode parent)
    {
        _parent = parent;
    }

    /// <summary>Returns the enumerator itself, because foreach calls this method first.</summary>
    /// <returns>A copy of this enumerator.</returns>
    public readonly ChildEnumerator GetEnumerator()
    {
        return this;
    }

    /// <summary>Moves to the next child.</summary>
    /// <returns>False after the last child.</returns>
    public bool MoveNext()
    {
        _current = _isStarted
            ? _current?.NextSibling
            : _parent.FirstChild;
        _isStarted = true;
        return _current is not null;
    }
}
