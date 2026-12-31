namespace HyperText.CodeGenerator;

// The place of a property within a group whose sides depend on the direction of the text. In
// "margin/block-start", the group is "margin" and the side is "block-start".
internal sealed class CssLogicalPlace
{
    public string Group { get; }

    public string Side { get; }

    private CssLogicalPlace(string group, string side)
    {
        Group = group;
        Side = side;
    }

    // The argument contains both names with a slash between them. The result consists of C#
    // identifiers.
    public static CssLogicalPlace Parse(string text)
    {
        var index = text.IndexOf('/');
        return new CssLogicalPlace(new NameDefinition(text[..index]).Identifier, new NameDefinition(text[(index + 1)..]).Identifier);
    }
}
