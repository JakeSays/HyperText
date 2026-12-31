using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Generates the class with the known words of all attributes that contain a list of words.
internal static class TokenSetGenerator
{
    private const string OutputFile = "Dom/Generated/SupportedTokens.cs";

    public static GeneratedFile CreateClass(string definitionFile, List<TokenSet> sets)
    {
        var source = new SourceBuilder();
        source.AppendComment($"CodeGenerator produced this file from {definitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
        source.AppendLine("using System.Collections.Immutable;");
        source.AppendEmptyLine();
        source.AppendLine("namespace HyperText.Dom;");
        source.AppendEmptyLine();
        source.AppendLine("internal static class SupportedTokens");
        source.OpenBlock();
        var isFirst = true;
        foreach (var set in sets)
        {
            if (!isFirst)
            {
                source.AppendEmptyLine();
            }

            isFirst = false;
            source.AppendLine($"public static ImmutableArray<string> {set.Name} {{ get; }} =");
            source.AppendLine("[");
            source.Indent();
            source.AppendLiteralList(set.Tokens, ",");
            source.Outdent();
            source.AppendLine("];");
        }

        source.CloseBlock();
        return new GeneratedFile(OutputFile, source.ToString());
    }
}
