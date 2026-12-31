namespace HyperText.Dom;

/// <summary>An attribute in the form of a node, for code that works with nodes only.</summary>
/// <remarks>
/// An element creates such a node when code requests it. The values themselves are in
/// <see cref="Element.Attributes" />.
/// </remarks>
public sealed class AttributeNode : Node
{
    private string _value;

    /// <summary>The name and namespace.</summary>
    public AttributeName Name { get; }

    /// <summary>The element that has this attribute, or null.</summary>
    public Element? OwnerElement { get; private set; }

    /// <summary>The value. Changing it changes the element too.</summary>
    public string Value
    {
        get => OwnerElement?.GetAttribute(Name) ?? _value;
        set
        {
            Document.RequireChangeable();
            _value = value;
            OwnerElement?.SetAttribute(Name, value);
        }
    }

    /// <summary>The name with its prefix.</summary>
    public override string NodeName => Name.QualifiedName;

    /// <summary>The same as <see cref="Value" />.</summary>
    public override string? NodeValue
    {
        get => Value;
        set => Value = value ?? "";
    }

    internal AttributeNode(Document document, AttributeName name, string value)
        : base(NodeKind.Attribute, document)
    {
        Name = name;
        _value = value;
    }

    internal void Attach(Element element)
    {
        OwnerElement = element;
        Document = element.Document;
    }

    // The element does not have the attribute anymore, so the node keeps the last value itself.
    internal void Detach(string value)
    {
        OwnerElement = null;
        _value = value;
    }

    private protected override Node CloneAlone(Document document)
    {
        return new AttributeNode(document, Name, Value);
    }

    private protected override bool HasEqualContent(Node other)
    {
        return other is AttributeNode attribute && attribute.Name.Equals(Name) && attribute.Value == Value;
    }
}
