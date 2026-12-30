namespace HyperText.Dom;

// For the children of a node that cannot have any.
internal sealed class EmptySequence : LiveSequence
{
    // The root only provides a document whose changes count.
    public EmptySequence(ContainerNode root)
        : base(root)
    {
    }

    protected override Node? FindNext(Node? node)
    {
        return null;
    }

    protected override Node? FindPrevious(Node node)
    {
        return null;
    }
}
