using System;
using System.Collections.Generic;
using System.IO;

namespace Std.Html.TableGenerator;

// Reads the definitions of the CSS keywords and properties, and checks that they fit together.
internal sealed class CssPropertyTable
{
    public const string LonghandFile = "CssLonghands.txt";
    public const string KeywordFile = "CssKeywords.txt";

    private const string ShorthandFile = "CssShorthands.txt";
    private const string AliasFile = "CssAliases.txt";
    private const string KeywordGrammar = "keywords ";
    private const string PendingGrammar = "later ";
    private const char TraitValueSeparator = '=';
    private const string LogicalTrait = "logical=";

    // For a property that the style engine always replaces by another one.
    private const string MissingField = "-";

    // The identifier for each keyword. The keys are in lower case.
    public SortedDictionary<string, string> Keywords { get; } = new(StringComparer.Ordinal);

    // The original texts of the keywords, in the same order.
    public SortedDictionary<string, string> KeywordTexts { get; } = new(StringComparer.Ordinal);

    public List<CssLonghand> Longhands { get; } = [];

    public List<CssShorthand> Shorthands { get; } = [];

    // The identifier of the property for each alias.
    public SortedDictionary<string, string> Aliases { get; } = new(StringComparer.Ordinal);

    private CssPropertyTable()
    {
    }

    public static CssPropertyTable Read(string directory)
    {
        var table = new CssPropertyTable();
        ReadLines(Path.Combine(directory, KeywordFile), table.AddKeyword);
        ReadLines(Path.Combine(directory, LonghandFile), table.AddLonghand);
        ReadLines(Path.Combine(directory, ShorthandFile), table.AddShorthand);
        ReadLines(Path.Combine(directory, AliasFile), table.AddAlias);
        return table;
    }

    private static void ReadLines(string path, Action<DefinitionLine> add)
    {
        var previous = "";
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            if (string.CompareOrdinal(previous, line.Text) >= 0)
            {
                throw line.CreateException($"'{line.Text}' does not come after '{previous}'");
            }

            add(line);
            previous = line.Text;
        }
    }

    private void AddKeyword(DefinitionLine line)
    {
        var text = line.Text;
        string identifier;
        if (text.Contains('|'))
        {
            var fields = line.SplitFields(2);
            text = fields[0];
            identifier = fields[1];
        }
        else
        {
            identifier = new NameDefinition(text).Identifier;
        }

        var name = text.ToLowerInvariant();
        Keywords.Add(name, identifier);
        KeywordTexts.Add(name, text);
    }

    private void AddLonghand(DefinitionLine line)
    {
        var fields = line.SplitFields(5);
        var traits = new List<string>();
        CssLogicalPlace? place = null;
        foreach (var trait in SplitWords(fields[1]))
        {
            if (!trait.Contains(TraitValueSeparator))
            {
                traits.Add(new NameDefinition(trait).Identifier);
            }
            else if (trait.StartsWith(LogicalTrait, StringComparison.Ordinal))
            {
                place = CssLogicalPlace.Parse(trait[LogicalTrait.Length..]);
            }
        }

        var grammar = fields[3];
        var keywords = new List<string>();
        if (grammar.StartsWith(KeywordGrammar, StringComparison.Ordinal))
        {
            foreach (var keyword in SplitWords(grammar[KeywordGrammar.Length..]))
            {
                if (!Keywords.TryGetValue(keyword, out var identifier))
                {
                    throw line.CreateException($"'{keyword}' is missing in {KeywordFile}");
                }

                keywords.Add(identifier);
            }
        }

        var reader = keywords.Count > 0
            ? null
            : ReadMethod(grammar);
        var field = ReadStyleField(line, fields[4]);
        Longhands.Add(new CssLonghand(fields[0], traits, fields[2], keywords, reader, place, field));
    }

    private static CssStyleField? ReadStyleField(DefinitionLine line, string text)
    {
        if (text is MissingField)
        {
            return null;
        }

        return SplitWords(text) is [var group, var type, var effect] && CssStyleField.IsType(type)
            ? new CssStyleField(new NameDefinition(group).Identifier, type, new NameDefinition(effect).Identifier)
            : throw line.CreateException($"'{text}' needs a group, a type and an effect");
    }

    private void AddShorthand(DefinitionLine line)
    {
        var fields = line.SplitFields(3);
        var longhands = new List<CssLonghand>();
        foreach (var name in SplitWords(fields[1]))
        {
            var longhand = Longhands.Find(item => item.Name == name)
                ?? throw line.CreateException($"'{name}' is missing in {LonghandFile}");
            longhands.Add(longhand);
        }

        Shorthands.Add(new CssShorthand(fields[0], new NameDefinition(fields[0]).Identifier, longhands, ReadMethod(fields[2])));
    }

    private void AddAlias(DefinitionLine line)
    {
        var fields = line.SplitFields(2);
        var identifier = Longhands.Find(longhand => longhand.Name == fields[1])?.Identifier
            ?? Shorthands.Find(shorthand => shorthand.Name == fields[1])?.Identifier
            ?? throw line.CreateException($"'{fields[1]}' is not a property");
        Aliases.Add(fields[0], identifier);
    }

    private static string? ReadMethod(string grammar)
    {
        return grammar.StartsWith(PendingGrammar, StringComparison.Ordinal)
            ? null
            : grammar;
    }

    private static string[] SplitWords(string text)
    {
        return text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
