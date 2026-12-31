using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Generates one enum for each set of keywords, and the class with the texts of all of them.
internal static class SvgKeywordGenerator
{
    private const string OutputDirectory = "Dom/Generated/Svg";
    private const string ClassName = "SvgKeywords";

    public static List<GeneratedFile> CreateEnums(string definitionFile, List<SvgKeywordSet> sets)
    {
        return sets.ConvertAll(set => CreateEnum(definitionFile, set));
    }

    public static GeneratedFile CreateClass(string definitionFile, List<SvgKeywordSet> sets)
    {
        var source = CreateSource(definitionFile);
        source.AppendComment("The keywords have the same order as the values of the enum.");
        source.AppendLine($"internal static class {ClassName}");
        source.OpenBlock();
        var isFirst = true;
        foreach (var set in sets)
        {
            if (!isFirst)
            {
                source.AppendEmptyLine();
            }

            isFirst = false;
            source.AppendLine($"public static SvgKeywordSet<{set.EnumName}> {set.PropertyName} {{ get; }} = new(");
            source.Indent();
            source.AppendLiteralList(set.Keywords.ConvertAll(keyword => keyword.Text), ");");
            source.Outdent();
        }

        source.CloseBlock();
        return new GeneratedFile($"{OutputDirectory}/{ClassName}.cs", source.ToString());
    }

    private static GeneratedFile CreateEnum(string definitionFile, SvgKeywordSet set)
    {
        var source = CreateSource(definitionFile);
        source.AppendSummary(set.Summary);
        source.AppendLine($"public enum {set.EnumName}");
        source.OpenBlock();
        var isFirst = true;
        foreach (var keyword in set.Keywords)
        {
            if (!isFirst)
            {
                source.AppendEmptyLine();
            }

            isFirst = false;
            source.AppendSummary($"The keyword <c>{keyword.Text}</c>.");
            source.AppendLine($"{keyword.Identifier},");
        }

        source.CloseBlock();
        return new GeneratedFile($"{OutputDirectory}/{set.EnumName}.cs", source.ToString());
    }

    private static SourceBuilder CreateSource(string definitionFile)
    {
        var source = new SourceBuilder();
        source.AppendComment($"CodeGenerator produced this file from {definitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
        source.AppendLine("namespace HyperText.Dom.Svg;");
        source.AppendEmptyLine();
        return source;
    }
}
