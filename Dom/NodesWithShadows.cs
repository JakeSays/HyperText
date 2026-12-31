namespace HyperText.Dom;

// Goes over a node and everything below it, including shadow trees. A shadow tree comes directly
// after its element, in front of the children. The contents of templates are not a part of this
// order.
internal struct NodesWithShadows
{
    private readonly Node _root;
    private Node? _current;
    private bool _hasStarted;

    public readonly Node Current => _current!;

    public NodesWithShadows(Node root)
    {
        _root = root;
    }

    public readonly NodesWithShadows GetEnumerator()
    {
        return this;
    }

    public bool MoveNext()
    {
        if (!_hasStarted)
        {
            _hasStarted = true;
            _current = _root;
            return true;
        }

        _current = _current is Element { ShadowRoot: { } shadowRoot }
            ? shadowRoot
            : FindNext(_current!);
        return _current is not null;
    }

    // The shadow tree of the node, if it has one, is already done.
    private readonly Node? FindNext(Node node)
    {
        if (node.FirstChild is not null)
        {
            return node.FirstChild;
        }

        while (node != _root)
        {
            if (node.NextSibling is not null)
            {
                return node.NextSibling;
            }

            if (node.Parent is not null)
            {
                node = node.Parent;
                continue;
            }

            // The end of a shadow tree.
            node = ((ShadowRoot)node).Host!;
            if (node.FirstChild is not null)
            {
                return node.FirstChild;
            }
        }

        return null;
    }
}
