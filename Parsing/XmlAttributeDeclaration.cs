namespace HyperText.Parsing;

// What a doctype says about one attribute of an element.
internal sealed class XmlAttributeDeclaration
{
    public string Name { get; }

    // Whether the value consists of words, so that additional spaces do not count.
    public bool IsTokenized { get; }

    // The value for tags where the attribute is missing, or null.
    public string? DefaultValue { get; }

    public XmlAttributeDeclaration(string name, bool isTokenized, string? defaultValue)
    {
        Name = name;
        IsTokenized = isTokenized;
        DefaultValue = defaultValue;
    }
}
