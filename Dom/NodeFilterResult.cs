namespace HyperText.Dom;

/// <summary>
/// What the filter of a <see cref="NodeIterator" /> or a <see cref="TreeWalker" /> decides about a
/// node.
/// </summary>
public enum NodeFilterResult
{
    /// <summary>The node is included.</summary>
    Accept,

    /// <summary>
    /// A walker leaves out the node with everything below it. An iterator leaves out only the node.
    /// </summary>
    Reject,

    /// <summary>The node is left out, but the nodes below it are not.</summary>
    Skip,
}
