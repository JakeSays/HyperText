namespace HyperText.Dom;

/// <summary>
/// A comment. Markup that the parser cannot use, such as an XML declaration, becomes a comment too.
/// </summary>
public sealed class Comment : CharacterData
{
    /// <summary>Always <c>#comment</c>.</summary>
    public override string NodeName => "#comment";

    internal Comment(Document document, string data)
        : base(NodeKind.Comment, document, data)
    {
    }

    private protected override Node CloneAlone(Document document)
    {
        return new Comment(document, Data);
    }
}
