using System.Collections.Generic;
using System.Linq;

namespace HyperText.CodeGenerator;

// Generates the enum of the character encodings, and the class that finds an encoding by its label.
internal sealed class EncodingLabelGenerator
{
    private const string OutputDirectory = "Parsing/Generated";
    private const string EnumType = "CharacterEncoding";
    private const string ClassName = "EncodingLabels";

    private readonly string _definitionFile;
    private readonly List<EncodingDefinition> _definitions;

    public EncodingLabelGenerator(string definitionFile, List<EncodingDefinition> definitions)
    {
        _definitionFile = definitionFile;
        _definitions = definitions;
    }

    public GeneratedFile CreateEnum()
    {
        var source = new SourceBuilder();
        AppendOrigin(source);
        source.AppendLine("namespace HyperText.Parsing;");
        source.AppendEmptyLine();
        source.AppendLine("// The character encodings that browsers support.");
        source.AppendLine($"internal enum {EnumType}");
        source.OpenBlock();
        foreach (var definition in _definitions)
        {
            source.AppendLine($"{definition.Identifier},");
        }

        source.CloseBlock();
        return new GeneratedFile($"{OutputDirectory}/{EnumType}.cs", source.ToString());
    }

    public GeneratedFile CreateClass()
    {
        var source = new SourceBuilder();
        AppendOrigin(source);
        source.AppendLine("using System;");
        source.AppendEmptyLine();
        source.AppendLine("namespace HyperText.Parsing;");
        source.AppendEmptyLine();
        source.AppendLine($"internal static class {ClassName}");
        source.OpenBlock();
        AppendGetName(source);
        source.AppendEmptyLine();
        var recognizer = new RecognizerGenerator(source, EnumType);
        var entries = _definitions
            .SelectMany(definition => definition.Labels.Select(label => new RecognizerEntry(label, $"{EnumType}.{definition.Identifier}")))
            .ToList();
        recognizer.AppendFind(entries);
        source.CloseBlock();
        return new GeneratedFile($"{OutputDirectory}/{ClassName}.cs", source.ToString());
    }

    private void AppendOrigin(SourceBuilder source)
    {
        source.AppendLine($"// CodeGenerator produced this file from {_definitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
    }

    private void AppendGetName(SourceBuilder source)
    {
        source.AppendLine($"public static string GetName({EnumType} encoding)");
        source.OpenBlock();
        source.AppendLine("switch (encoding)");
        source.OpenBlock();
        foreach (var definition in _definitions)
        {
            source.AppendLine($"case {EnumType}.{definition.Identifier}:");
            source.Indent();
            source.AppendLine($"return \"{definition.Name}\";");
            source.Outdent();
        }

        source.AppendLine("default:");
        source.Indent();
        source.AppendLine("throw new ArgumentOutOfRangeException(nameof(encoding), encoding, \"The value is not an encoding.\");");
        source.Outdent();
        source.CloseBlock();
        source.CloseBlock();
    }
}
