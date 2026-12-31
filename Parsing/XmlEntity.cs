namespace HyperText.Parsing;

// Text that a doctype declares under a name.
internal sealed class XmlEntity
{
    public string Name { get; }

    // Null for an entity in another file, which is never loaded.
    public string? Text { get; }

    // Whether the entity is something else than XML, such as an image. Such a name is only possible
    // in an attribute.
    public bool IsUnparsed { get; }

    // Whether the parser is inside of the text. An entity must not contain itself.
    public bool IsOpen { get; set; }

    public XmlEntity(string name, string? text, bool isUnparsed)
    {
        Name = name;
        Text = text;
        IsUnparsed = isUnparsed;
    }
}
