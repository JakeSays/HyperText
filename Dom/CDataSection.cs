namespace HyperText.Dom;

/// <summary>Text of an XML document that was marked with <c>&lt;![CDATA[</c>.</summary>
public sealed class CDataSection : Text
{
    /// <summary>Always <c>#cdata-section</c>.</summary>
    public override string NodeName => "#cdata-section";

    internal CDataSection(Document document, string data)
        : base(NodeKind.CDataSection, document, data)
    {
    }

    private protected override Text CreateSimilar(Document document, string data)
    {
        return new CDataSection(document, data);
    }
}
