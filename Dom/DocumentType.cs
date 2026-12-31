namespace HyperText.Dom;

/// <summary>
/// The doctype at the start of a document, which decides the <see cref="DocumentMode" />.
/// </summary>
public sealed class DocumentType : Node
{
    /// <summary>
    /// The name after <c>&lt;!DOCTYPE</c>, which is "html" for every HTML document.
    /// </summary>
    public string Name { get; }

    /// <summary>The public identifier, or an empty string if it is missing.</summary>
    public string PublicId { get; }

    /// <summary>The system identifier, or an empty string if it is missing.</summary>
    public string SystemId { get; }

    /// <summary>The same as <see cref="Name" />.</summary>
    public override string NodeName => Name;

    internal DocumentType(Document document, string name, string publicId, string systemId)
        : base(NodeKind.DocumentType, document)
    {
        Name = name;
        PublicId = publicId;
        SystemId = systemId;
    }

    private protected override Node CloneAlone(Document document)
    {
        return new DocumentType(document, Name, PublicId, SystemId);
    }

    private protected override bool HasEqualContent(Node other)
    {
        return other is DocumentType type && type.Name == Name && type.PublicId == PublicId && type.SystemId == SystemId;
    }
}
