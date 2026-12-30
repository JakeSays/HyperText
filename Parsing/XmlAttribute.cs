namespace HyperText.Parsing;

// An attribute of a start tag, before its prefix is replaced by a namespace.
internal readonly struct XmlAttribute
{
    // The name with its prefix.
    public string Name { get; }

    public string Value { get; }

    public XmlAttribute(string name, string value)
    {
        Name = name;
        Value = value;
    }
}
