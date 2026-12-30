namespace HyperText.Dom.XPath;

// What an expression is evaluated for: a node, and its place in the list that a predicate filters.
internal readonly struct XPathContext
{
    public Node Node { get; }

    // The first one is 1.
    public int Position { get; }

    public int Size { get; }

    public XPathContext(Node node, int position, int size)
    {
        Node = node;
        Position = position;
        Size = size;
    }
}
