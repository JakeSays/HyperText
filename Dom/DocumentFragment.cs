namespace HyperText.Dom;

/// <summary>
/// A list of nodes outside of the document's tree, such as the contents of a template.
/// </summary>
public class DocumentFragment : ContainerNode
{
    /// <summary>
    /// The template whose contents this fragment holds, or the element that a
    /// <see cref="ShadowRoot" /> belongs to. For any other fragment, the value is null.
    /// </summary>
    /// <remarks>An element must not end up inside its own fragment.</remarks>
    public Element? Host { get; }

    /// <summary>Always <c>#document-fragment</c>.</summary>
    public sealed override string NodeName => "#document-fragment";

    internal DocumentFragment(Document document, Element? host)
        : base(NodeKind.DocumentFragment, document)
    {
        Host = host;
    }

    /// <summary>Finds the first element with an id.</summary>
    /// <param name="id">The id. The search is case-sensitive.</param>
    /// <returns>The element, or null if the id does not occur.</returns>
    public Element? FindElementById(string id)
    {
        return FindById(id);
    }

    // The copy of a shadow root or of a template's contents is an ordinary fragment.
    private protected sealed override Node CloneAlone(Document document)
    {
        return new DocumentFragment(document, null);
    }
}
