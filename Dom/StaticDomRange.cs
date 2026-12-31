namespace HyperText.Dom;

/// <summary>
/// A range whose ends stay the same when the tree changes. The ends can become invalid that way.
/// </summary>
public sealed class StaticDomRange : AbstractDomRange
{
    /// <summary>Where the range starts.</summary>
    public override DomPosition Start { get; }

    /// <summary>Where the range ends.</summary>
    public override DomPosition End { get; }

    /// <summary>
    /// Whether both ends still exist, are in the same tree and are in the right order.
    /// </summary>
    public bool IsValid => Start.Offset <= Start.Node.GetLength()
        && End.Offset <= End.Node.GetLength()
        && Start.Node.GetRoot() == End.Node.GetRoot()
        && Start.CompareTo(End) <= 0;

    /// <summary>Creates a range.</summary>
    /// <param name="start">Where the range starts.</param>
    /// <param name="end">Where the range ends.</param>
    /// <exception cref="DomException">
    /// One of the ends is inside of a doctype or an attribute.
    /// </exception>
    public StaticDomRange(DomPosition start, DomPosition end)
    {
        if (start.Node.Kind is NodeKind.DocumentType or NodeKind.Attribute || end.Node.Kind is NodeKind.DocumentType or NodeKind.Attribute)
        {
            throw new DomException(DomErrorKind.InvalidNodeType, "A range cannot end inside of a doctype or an attribute.");
        }

        Start = start;
        End = end;
    }
}
