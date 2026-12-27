using System.Collections.Generic;

namespace Std.Html.TableGenerator;

// A CSS property with a value of its own.
internal sealed class CssLonghand
{
    private const string InheritedTrait = "Inherited";

    public string Name { get; }

    public string Identifier { get; }

    // The traits that lack a value, as C# identifiers.
    public List<string> Traits { get; }

    public string InitialText { get; }

    // Either the value consists of one of these keywords, or it needs a method of its own.
    public List<string> Keywords { get; }

    // Null if the property has keywords, or if the method does not exist yet.
    public string? Reader { get; }

    // Null if the direction of the text does not matter for the property.
    public CssLogicalPlace? Place { get; }

    // Null if the style engine replaces the property by another one.
    public CssStyleField? Field { get; }

    public bool IsInherited => Traits.Contains(InheritedTrait);

    public CssLonghand(
        string name,
        List<string> traits,
        string initialText,
        List<string> keywords,
        string? reader,
        CssLogicalPlace? place,
        CssStyleField? field)
    {
        Name = name;
        Identifier = new NameDefinition(name).Identifier;
        Traits = traits;
        InitialText = initialText;
        Keywords = keywords;
        Reader = reader;
        Place = place;
        Field = field;
    }
}
