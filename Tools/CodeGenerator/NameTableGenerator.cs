using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Generates the C# files for one table: the enum, if the table has one, and the class with the name objects.
internal sealed class NameTableGenerator
{
    private const string OutputDirectory = "Dom/Generated";

    private readonly NameTable _table;
    private readonly List<NameDefinition> _definitions;

    public NameTableGenerator(NameTable table, List<NameDefinition> definitions)
    {
        _table = table;
        _definitions = definitions;
    }

    public GeneratedFile CreateEnum(string enumType)
    {
        var source = new SourceBuilder();
        AppendOrigin(source);
        source.AppendLine("namespace HyperText.Dom;");
        source.AppendEmptyLine();
        source.AppendLine($"/// <summary>The {_table.EnumParameter}s that HTML defines, for code that switches on them.</summary>");
        source.AppendLine($"public enum {enumType}");
        source.OpenBlock();
        source.AppendLine($"/// <summary>Any other {_table.EnumParameter}.</summary>");
        source.AppendLine("Unknown,");
        foreach (var definition in _definitions)
        {
            source.AppendEmptyLine();
            source.AppendLine($"/// <summary>The <c>{definition.Name}</c> {_table.EnumParameter}.</summary>");
            source.AppendLine($"{definition.Identifier},");
        }

        source.CloseBlock();
        return new GeneratedFile($"{OutputDirectory}/{enumType}.cs", source.ToString());
    }

    public GeneratedFile CreateClass()
    {
        var source = new SourceBuilder();
        AppendOrigin(source);
        source.AppendLine("using System;");
        source.AppendEmptyLine();
        source.AppendLine("namespace HyperText.Dom;");
        source.AppendEmptyLine();
        source.AppendLine($"internal static class {_table.ClassName}");
        source.OpenBlock();
        foreach (var definition in _definitions)
        {
            var arguments = CreateArguments(definition);
            source.AppendLine($"public static {_table.NameType} {definition.Identifier} {{ get; }} = new({arguments});");
            source.AppendEmptyLine();
        }

        if (_table.EnumType is not null)
        {
            AppendLookup(source, _table.EnumType);
            source.AppendEmptyLine();
        }

        var recognizer = new RecognizerGenerator(source, _table.NameType);
        var entries = _definitions.ConvertAll(definition => new RecognizerEntry(definition.Name, definition.Identifier));
        recognizer.AppendFind(entries);
        source.CloseBlock();
        return new GeneratedFile($"{OutputDirectory}/{_table.ClassName}.cs", source.ToString());
    }

    private void AppendOrigin(SourceBuilder source)
    {
        source.AppendLine($"// CodeGenerator produced this file from {_table.DefinitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
    }

    private string CreateArguments(NameDefinition definition)
    {
        var name = $"{_table.LeadingArguments}\"{definition.Name}\"";
        return _table.EnumType is null
            ? $"{name}, HtmlTag.Unknown"
            : $"{name}, {_table.EnumType}.{definition.Identifier}";
    }

    private void AppendLookup(SourceBuilder source, string enumType)
    {
        source.AppendLine($"public static {_table.NameType} Get{_table.NameType}({enumType} {_table.EnumParameter})");
        source.OpenBlock();
        source.AppendLine($"switch ({_table.EnumParameter})");
        source.OpenBlock();
        foreach (var definition in _definitions)
        {
            source.AppendLine($"case {enumType}.{definition.Identifier}:");
            source.Indent();
            source.AppendLine($"return {definition.Identifier};");
            source.Outdent();
        }

        source.AppendLine("default:");
        source.Indent();
        source.AppendLine($"throw new ArgumentOutOfRangeException(nameof({_table.EnumParameter}), {_table.EnumParameter}, \"Only a known value has a name object.\");");
        source.Outdent();
        source.CloseBlock();
        source.CloseBlock();
    }
}
