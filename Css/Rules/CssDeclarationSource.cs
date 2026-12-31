using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// A valid declaration together with its place in the text. Only applications that change rules need
// the places.
internal sealed class CssDeclarationSource
{
    // From the name to the end of the value. White space and comments can follow at the end.
    public CssSourceRange Range { get; }

    // The usual name of the property, the shorthand or the descriptor
    public string Name { get; }

    // The properties with their values. There are several for a shorthand, and none for a
    // descriptor.
    public ImmutableArray<CssDeclaration> Properties { get; }

    // The value of a descriptor, or null for properties
    public CssValue? DescriptorValue { get; }

    public bool IsImportant => Properties is [{ IsImportant: true }, ..];

    public CssDeclarationSource(CssSourceRange range, ImmutableArray<CssDeclaration> properties)
    {
        Range = range;
        if (properties[0].Shorthand is { } shorthand)
        {
            Name = CssProperties.GetName(shorthand);
            Properties = ReplaceMissingParts(properties);
        }
        else
        {
            Name = properties[0].Name;
            Properties = properties;
        }
    }

    public CssDeclarationSource(CssSourceRange range, string name, CssValue descriptorValue)
    {
        Range = range;
        Name = name;
        Properties = [];
        DescriptorValue = descriptorValue;
    }

    // The parser uses the word "initial" for some parts that a shorthand does not contain. In the
    // text itself, it can only be the whole value.
    private static ImmutableArray<CssDeclaration> ReplaceMissingParts(ImmutableArray<CssDeclaration> properties)
    {
        if (properties.All(IsInitial))
        {
            return properties;
        }

        return
        [
            .. properties.Select(static declaration => IsInitial(declaration)
                ? new CssDeclaration(declaration.Property, CssInitialValues.GetValue(declaration.Property), declaration.IsImportant, declaration.Shorthand, true)
                : declaration),
        ];
    }

    private static bool IsInitial(CssDeclaration declaration)
    {
        return declaration.Value is CssKeywordValue { Keyword: CssValueKeyword.Initial };
    }
}
