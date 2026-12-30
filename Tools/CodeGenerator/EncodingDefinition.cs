using System.Collections.Immutable;

namespace HyperText.CodeGenerator;

// A character encoding with its enum value, its name and all labels that messages use for it.
internal sealed class EncodingDefinition
{
    public string Identifier { get; }

    public string Name { get; }

    public ImmutableArray<string> Labels { get; }

    public EncodingDefinition(string identifier, string name, ImmutableArray<string> labels)
    {
        Identifier = identifier;
        Name = name;
        Labels = labels;
    }
}
