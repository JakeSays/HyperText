using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Generates the class with the keywords of all attributes that only allow certain ones.
internal static class KeywordSetGenerator
{
    private const string OutputFile = "Dom/Generated/AttributeKeywords.cs";

    public static GeneratedFile CreateClass(string definitionFile, List<KeywordSet> sets)
    {
        var source = new SourceBuilder();
        source.AppendLine($"// CodeGenerator produced this file from {definitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
        source.AppendLine("namespace HyperText.Dom;");
        source.AppendEmptyLine();
        source.AppendLine("internal static class AttributeKeywords");
        source.OpenBlock();
        var isFirst = true;
        foreach (var set in sets)
        {
            if (!isFirst)
            {
                source.AppendEmptyLine();
            }

            isFirst = false;
            source.AppendLine($"public static KeywordRules {set.Name} {{ get; }} = new(");
            source.Indent();
            source.AppendLine($"{CreateLiteral(set.Missing)},");
            source.AppendLine($"{CreateLiteral(set.Invalid)},");
            source.AppendLine($"{CreateLiteral(set.Empty)},");
            source.AppendLiteralList(set.Keywords, ");");
            source.Outdent();
        }

        source.CloseBlock();
        return new GeneratedFile(OutputFile, source.ToString());
    }

    private static string CreateLiteral(string? keyword)
    {
        return keyword is null
            ? "null"
            : $"\"{keyword}\"";
    }
}
