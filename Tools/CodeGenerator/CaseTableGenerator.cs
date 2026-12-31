using System.Collections.Generic;
using System.Linq;

namespace HyperText.CodeGenerator;

// Generates the class for one case table. The table only has entries with capital letters, such as
// "viewBox".
internal sealed class CaseTableGenerator
{
    private const string OutputDirectory = "Parsing/Generated";

    private readonly CaseTable _table;
    private readonly List<RecognizerEntry> _entries;

    public CaseTableGenerator(CaseTable table, List<NameDefinition> definitions)
    {
        _table = table;
        _entries = definitions
            .Where(definition => definition.Name.Any(char.IsAsciiLetterUpper))
            .Select(definition => new RecognizerEntry(definition.Name.ToLowerInvariant(), $"\"{definition.Name}\""))
            .ToList();
    }

    public GeneratedFile CreateClass()
    {
        var source = new SourceBuilder();
        source.AppendComment($"CodeGenerator produced this file from {_table.DefinitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
        source.AppendLine("using System;");
        source.AppendEmptyLine();
        source.AppendLine("namespace HyperText.Parsing;");
        source.AppendEmptyLine();
        source.AppendComment("Restores the case of a name, because the tokenizer reports every name in lower case.");
        source.AppendLine($"internal static class {_table.ClassName}");
        source.OpenBlock();
        var recognizer = new RecognizerGenerator(source, "string");
        recognizer.AppendFind(_entries);
        source.CloseBlock();
        return new GeneratedFile($"{OutputDirectory}/{_table.ClassName}.cs", source.ToString());
    }
}
