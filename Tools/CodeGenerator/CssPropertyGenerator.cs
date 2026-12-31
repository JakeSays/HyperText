using System;
using System.Collections.Generic;
using System.Linq;

namespace HyperText.CodeGenerator;

// Generates the enums and tables of the CSS keywords and properties, and the methods that choose
// how a value is read.
internal sealed class CssPropertyGenerator
{
    private const string OutputDirectory = "Css/Generated";
    private const string RootNamespace = "HyperText.Css";
    private const string PropertyNamespace = "HyperText.Css.Properties";
    private const string ValueNamespace = "HyperText.Css.Values";
    private const string ParsedValueType = "CssValue?";
    private const string PropertyType = "CssPropertyId";
    private const string KeywordType = "CssValueKeyword";
    private const string TraitType = "CssPropertyTraits";
    private const string SideType = "CssLogicalSide";
    private const string PropertyParameter = "property";
    private const string CustomProperty = "Custom";
    private const string AllProperty = "All";
    private const string AllName = "all";

    private readonly CssPropertyTable _table;
    private readonly string _colorFile;
    private readonly List<NamedColor> _colors;

    public CssPropertyGenerator(CssPropertyTable table, string colorFile, List<NamedColor> colors)
    {
        _table = table;
        _colorFile = colorFile;
        _colors = colors;
    }

    public List<GeneratedFile> CreateFiles()
    {
        return
        [
            CreateKeywordEnum(),
            CreateKeywordClass(),
            CreateColorClass(),
            CreatePropertyEnum(),
            CreatePropertyClass(),
            CreatePropertyKeywordClass(),
            CreateLogicalPropertyClass(),
            CreateReader("CssValueReader", ParsedValueType, _table.Longhands.ToLookup(longhand => longhand.Reader, longhand => longhand.Identifier)),
            CreateReader("CssShorthandReader", "bool", _table.Shorthands.ToLookup(string? (shorthand) => shorthand.Reader, shorthand => shorthand.Identifier)),
        ];
    }

    private GeneratedFile CreateKeywordEnum()
    {
        var source = CreateSource(CssPropertyTable.KeywordFile);
        source.AppendLine($"internal enum {KeywordType} : ushort");
        source.OpenBlock();
        foreach (var identifier in _table.Keywords.Values)
        {
            source.AppendLine($"{identifier},");
        }

        return CloseFile(source, KeywordType);
    }

    private GeneratedFile CreateKeywordClass()
    {
        const string ClassName = "CssValueKeywords";
        var source = CreateSource(CssPropertyTable.KeywordFile, "System", "System.Collections.Immutable");
        source.AppendLine($"internal static class {ClassName}");
        source.OpenBlock();
        source.AppendLine($"public const int Count = {_table.Keywords.Count};");
        source.AppendLine($"public const int MaximumLength = {_table.Keywords.Keys.Max(name => name.Length)};");
        source.AppendEmptyLine();
        source.AppendComment("In the order of the enum.");
        source.AppendLine("private static readonly ImmutableArray<string> Texts =");
        source.AppendLine("[");
        source.Indent();
        source.AppendList([.. _table.KeywordTexts.Values.Select(text => $"\"{text}\"")], ",");
        source.Outdent();
        source.AppendLine("];");
        source.AppendEmptyLine();
        source.AppendLine($"public static string GetText({KeywordType} keyword)");
        source.OpenBlock();
        source.AppendLine("return Texts[(int)keyword];");
        source.CloseBlock();
        source.AppendEmptyLine();
        var recognizer = new RecognizerGenerator(source, KeywordType);
        recognizer.AppendFind([.. _table.Keywords.Select(keyword => new RecognizerEntry(keyword.Key, $"{KeywordType}.{keyword.Value}"))]);
        return CloseFile(source, ClassName);
    }

    private GeneratedFile CreateColorClass()
    {
        const string ClassName = "CssNamedColors";
        var source = CreateSource(_colorFile);
        source.AppendLine($"internal static class {ClassName}");
        source.OpenBlock();
        source.AppendComment("The bytes of the number are alpha, red, green and blue.");
        source.AppendLine($"public static uint? Find({KeywordType} keyword)");
        source.OpenBlock();
        source.AppendLine("return keyword switch");
        source.AppendLine("{");
        source.Indent();
        foreach (var color in _colors)
        {
            // Chromium only supports two of the names in the old attributes of HTML.
            if (_table.Keywords.TryGetValue(color.Name, out var identifier))
            {
                source.AppendLine($"{KeywordType}.{identifier} => 0xFF{color.Digits},");
            }
        }

        source.AppendLine("_ => null,");
        source.Outdent();
        source.AppendLine("};");
        source.CloseBlock();
        return CloseFile(source, ClassName);
    }

    private GeneratedFile CreatePropertyEnum()
    {
        var source = CreateSource(CssPropertyTable.LonghandFile);
        source.AppendComment("The properties with a value of their own come first. The shorthands follow.");
        source.AppendLine($"internal enum {PropertyType} : ushort");
        source.OpenBlock();
        source.AppendComment("Every property whose name starts with \"--\".");
        source.AppendLine($"{CustomProperty},");
        source.AppendEmptyLine();
        source.AppendComment("Stands for almost all other properties, but only has the keywords that every property has.");
        source.AppendLine($"{AllProperty},");
        source.AppendEmptyLine();
        foreach (var longhand in _table.Longhands)
        {
            source.AppendLine($"{longhand.Identifier},");
        }

        source.AppendEmptyLine();
        foreach (var shorthand in _table.Shorthands)
        {
            source.AppendLine($"{shorthand.Identifier},");
        }

        return CloseFile(source, PropertyType);
    }

    private GeneratedFile CreatePropertyClass()
    {
        const string ClassName = "CssProperties";
        var names = _table.Longhands.Select(longhand => longhand.Name).Concat(_table.Shorthands.Select(shorthand => shorthand.Name));
        var identifiers = _table.Longhands.Select(longhand => longhand.Identifier).Concat(_table.Shorthands.Select(shorthand => shorthand.Identifier));
        var entries = names.Zip(identifiers, CreateEntry)
            .Append(CreateEntry(AllName, AllProperty))
            .Concat(_table.Aliases.Select(alias => CreateEntry(alias.Key, alias.Value)))
            .ToList();
        var source = CreateSource(CssPropertyTable.LonghandFile, "System", "System.Collections.Immutable", PropertyNamespace);
        source.AppendLine($"internal static class {ClassName}");
        source.OpenBlock();
        source.AppendLine($"public const int Count = {_table.Longhands.Count + _table.Shorthands.Count + 2};");
        source.AppendLine($"public const int MaximumNameLength = {entries.Max(entry => entry.Text.Length)};");
        source.AppendLine($"public const {PropertyType} FirstLonghand = {PropertyType}.{_table.Longhands[0].Identifier};");
        source.AppendLine($"public const {PropertyType} FirstShorthand = {PropertyType}.{_table.Shorthands[0].Identifier};");
        source.AppendEmptyLine();
        AppendTable(source, "string", "Names", [.. names.Prepend(AllName).Prepend("").Select(name => $"\"{name}\"")]);
        AppendTable(source, TraitType, "Traits", [.. _table.Longhands.Select(CreateTraits)]);
        AppendTable(source, "string", "InitialTexts", [.. _table.Longhands.Select(longhand => $"\"{longhand.InitialText}\"")]);
        AppendTable(source, $"ImmutableArray<{PropertyType}>", "Longhands", [.. _table.Shorthands.Select(CreateLonghandList)]);
        source.AppendComment("A custom property does not have a name here.");
        AppendGetter(source, "string GetName", "Names[(int)property]");
        source.AppendLine($"public static bool IsShorthand({PropertyType} {PropertyParameter})");
        source.OpenBlock();
        source.AppendLine("return property >= FirstShorthand;");
        source.CloseBlock();
        source.AppendEmptyLine();
        AppendGetter(source, $"{TraitType} GetTraits", "Traits[property - FirstLonghand]");
        AppendGetter(source, "string GetInitialText", "InitialTexts[property - FirstLonghand]");
        AppendGetter(source, $"ImmutableArray<{PropertyType}> GetLonghands", "Longhands[property - FirstShorthand]");
        new RecognizerGenerator(source, PropertyType).AppendFind(entries);
        return CloseFile(source, ClassName);
    }

    private GeneratedFile CreatePropertyKeywordClass()
    {
        const string ClassName = "CssPropertyKeywords";
        var source = CreateSource(CssPropertyTable.LonghandFile, "System");
        source.AppendComment("The properties whose value is a single keyword.");
        source.AppendLine($"internal static class {ClassName}");
        source.OpenBlock();
        source.AppendLine($"public static bool IsValid({PropertyType} {PropertyParameter}, {KeywordType} keyword)");
        source.OpenBlock();
        OpenPropertySwitch(source);
        foreach (var group in _table.Longhands.GroupBy(longhand => string.Join(' ', longhand.Keywords)).Where(group => group.Key is not ""))
        {
            var keywords = group.First().Keywords.ConvertAll(keyword => $"{KeywordType}.{keyword}");
            AppendCases(source, group.Select(longhand => longhand.Identifier));
            source.Indent();
            source.AppendLine("return keyword is");
            source.Indent();
            source.AppendList(keywords, " or", ";");
            source.Outdent();
            source.Outdent();
        }

        AppendCases(source, _table.Longhands.Where(longhand => longhand.Keywords.Count == 0).Select(longhand => longhand.Identifier));
        source.Indent();
        source.AppendLine("return false;");
        source.Outdent();
        ClosePropertySwitch(source);
        source.CloseBlock();
        return CloseFile(source, ClassName);
    }

    private GeneratedFile CreateLogicalPropertyClass()
    {
        const string ClassName = "CssLogicalProperties";
        var longhands = _table.Longhands.Where(longhand => longhand.Place is not null).ToList();
        var source = CreateSource(CssPropertyTable.LonghandFile, "System", PropertyNamespace);
        source.AppendComment("Groups of properties for the sides of a box, such as \"margin-left\" and \"margin-inline-start\".");
        source.AppendLine($"internal static class {ClassName}");
        source.OpenBlock();
        source.AppendComment("The result is null if the property does not belong to such a group.");
        source.AppendLine($"public static {SideType}? FindSide({PropertyType} {PropertyParameter})");
        source.OpenBlock();
        source.AppendLine($"switch ({PropertyParameter})");
        source.OpenBlock();
        foreach (var side in longhands.GroupBy(longhand => longhand.Place!.Side).OrderBy(side => side.Key, StringComparer.Ordinal))
        {
            AppendCases(source, side.Select(longhand => longhand.Identifier));
            source.Indent();
            source.AppendLine($"return {SideType}.{side.Key};");
            source.Outdent();
        }

        source.AppendLine("default:");
        source.Indent();
        source.AppendLine("return null;");
        source.Outdent();
        source.CloseBlock();
        source.CloseBlock();
        source.AppendEmptyLine();
        source.AppendComment("The property for another side of the same group.");
        source.AppendLine($"public static {PropertyType} GetProperty({PropertyType} {PropertyParameter}, {SideType} side)");
        source.OpenBlock();
        OpenPropertySwitch(source);
        foreach (var group in longhands.GroupBy(longhand => longhand.Place!.Group).OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            AppendCases(source, group.Select(longhand => longhand.Identifier));
            source.Indent();
            source.AppendLine("return side switch");
            source.AppendLine("{");
            source.Indent();
            foreach (var longhand in group.OrderBy(longhand => longhand.Place!.Side, StringComparer.Ordinal))
            {
                source.AppendLine($"{SideType}.{longhand.Place!.Side} => {PropertyType}.{longhand.Identifier},");
            }

            source.AppendLine("_ => throw new ArgumentOutOfRangeException(nameof(side), side, \"The group does not have such a side.\"),");
            source.Outdent();
            source.AppendLine("};");
            source.Outdent();
        }

        ClosePropertySwitch(source);
        source.CloseBlock();
        return CloseFile(source, ClassName);
    }

    // The other part of the class contains the methods. A property that only has keywords does not
    // need one.
    private static GeneratedFile CreateReader(string className, string resultType, ILookup<string?, string> properties)
    {
        var source = resultType is ParsedValueType
            ? CreateSourceIn(PropertyNamespace, CssPropertyTable.LonghandFile, "System", ValueNamespace)
            : CreateSourceIn(PropertyNamespace, CssPropertyTable.LonghandFile, "System");
        source.AppendLine($"internal sealed partial class {className}");
        source.OpenBlock();
        source.AppendLine($"private {resultType} ReadProperty({PropertyType} {PropertyParameter})");
        source.OpenBlock();
        OpenPropertySwitch(source);
        foreach (var group in properties.Where(group => group.Key is not null).OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            AppendCases(source, group);
            source.Indent();
            source.AppendLine($"return Read{group.Key}();");
            source.Outdent();
        }

        if (properties.Contains(null))
        {
            AppendCases(source, properties[null]);
            source.Indent();
            source.AppendLine("return default;");
            source.Outdent();
        }

        ClosePropertySwitch(source);
        source.CloseBlock();
        return CloseFile(source, $"Properties/{className}.Properties");
    }

    private static SourceBuilder CreateSource(string definitionFile, params string[] usedNamespaces)
    {
        return CreateSourceIn(RootNamespace, definitionFile, usedNamespaces);
    }

    private static SourceBuilder CreateSourceIn(string ownNamespace, string definitionFile, params string[] usedNamespaces)
    {
        var source = new SourceBuilder();
        source.AppendComment($"CodeGenerator produced this file from {definitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
        foreach (var name in usedNamespaces)
        {
            source.AppendLine($"using {name};");
        }

        if (usedNamespaces.Length > 0)
        {
            source.AppendEmptyLine();
        }

        source.AppendLine($"namespace {ownNamespace};");
        source.AppendEmptyLine();
        return source;
    }

    private static GeneratedFile CloseFile(SourceBuilder source, string fileName)
    {
        source.CloseBlock();
        return new GeneratedFile($"{OutputDirectory}/{fileName}.cs", source.ToString());
    }

    private static RecognizerEntry CreateEntry(string name, string identifier)
    {
        return new RecognizerEntry(name, $"{PropertyType}.{identifier}");
    }

    private static string CreateTraits(CssLonghand longhand)
    {
        return longhand.Traits.Count == 0
            ? $"{TraitType}.None"
            : string.Join(" | ", longhand.Traits.Select(trait => $"{TraitType}.{trait}"));
    }

    private static string CreateLonghandList(CssShorthand shorthand)
    {
        return $"[{string.Join(", ", shorthand.Longhands.Select(longhand => $"{PropertyType}.{longhand.Identifier}"))}]";
    }

    private static void AppendTable(SourceBuilder source, string elementType, string name, List<string> elements)
    {
        source.AppendLine($"private static readonly ImmutableArray<{elementType}> {name} =");
        source.AppendLine("[");
        source.Indent();
        foreach (var element in elements)
        {
            source.AppendLine($"{element},");
        }

        source.Outdent();
        source.AppendLine("];");
        source.AppendEmptyLine();
    }

    private static void AppendGetter(SourceBuilder source, string signature, string result)
    {
        source.AppendLine($"public static {signature}({PropertyType} {PropertyParameter})");
        source.OpenBlock();
        source.AppendLine($"return {result};");
        source.CloseBlock();
        source.AppendEmptyLine();
    }

    private static void OpenPropertySwitch(SourceBuilder source)
    {
        source.AppendLine($"switch ({PropertyParameter})");
        source.OpenBlock();
    }

    private static void AppendCases(SourceBuilder source, IEnumerable<string> identifiers)
    {
        foreach (var identifier in identifiers)
        {
            source.AppendLine($"case {PropertyType}.{identifier}:");
        }
    }

    private static void ClosePropertySwitch(SourceBuilder source)
    {
        source.AppendLine("default:");
        source.Indent();
        source.AppendLine($"throw new ArgumentOutOfRangeException(nameof({PropertyParameter}), {PropertyParameter}, \"The property has a different kind.\");");
        source.Outdent();
        source.CloseBlock();
    }
}
