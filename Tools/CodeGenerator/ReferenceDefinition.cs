namespace HyperText.CodeGenerator;

// One character reference: the characters after the ampersand, and the text that replaces them.
internal sealed class ReferenceDefinition
{
    public string Name { get; }

    public string Text { get; }

    public ReferenceDefinition(string name, string text)
    {
        Name = name;
        Text = text;
    }
}
