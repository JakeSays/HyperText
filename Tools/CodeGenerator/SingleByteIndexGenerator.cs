using System.Collections.Generic;
using System.Linq;

namespace HyperText.CodeGenerator;

// Generates the class with the tables of the encodings that have one byte per character.
internal sealed class SingleByteIndexGenerator
{
    private const string OutputPath = "Parsing/Generated/SingleByteIndexes.cs";
    private const int CharactersPerLine = 16;

    private readonly string _definitionFile;
    private readonly List<SingleByteIndex> _indexes;

    public SingleByteIndexGenerator(string definitionFile, List<SingleByteIndex> indexes)
    {
        _definitionFile = definitionFile;
        _indexes = indexes;
    }

    public GeneratedFile CreateClass()
    {
        var source = new SourceBuilder();
        source.AppendLine($"// CodeGenerator produced this file from {_definitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
        source.AppendLine("using System;");
        source.AppendEmptyLine();
        source.AppendLine("namespace HyperText.Parsing;");
        source.AppendEmptyLine();
        source.AppendLine("internal static class SingleByteIndexes");
        source.OpenBlock();
        foreach (var index in _indexes)
        {
            AppendConstant(source, index);
            source.AppendEmptyLine();
        }

        AppendLookup(source);
        source.CloseBlock();
        return new GeneratedFile(OutputPath, source.ToString());
    }

    private static void AppendConstant(SourceBuilder source, SingleByteIndex index)
    {
        source.AppendLine($"private const string {index.EncodingIdentifier} =");
        source.Indent();
        var lines = index.Characters.Chunk(CharactersPerLine).ToList();
        for (var i = 0; i < lines.Count; i++)
        {
            var escapes = string.Concat(lines[i].Select(character => $"\\u{(int)character:X4}"));
            var start = i == 0
                ? ""
                : "+ ";
            var end = i == lines.Count - 1
                ? ";"
                : "";
            source.AppendLine($"{start}\"{escapes}\"{end}");
        }

        source.Outdent();
    }

    private void AppendLookup(SourceBuilder source)
    {
        source.AppendLine("// The characters for the bytes from 0x80 on. U+FFFD stands for a byte that is not used.");
        source.AppendLine("public static string GetCharacters(CharacterEncoding encoding)");
        source.OpenBlock();
        source.AppendLine("switch (encoding)");
        source.OpenBlock();
        foreach (var index in _indexes)
        {
            source.AppendLine($"case CharacterEncoding.{index.EncodingIdentifier}:");
            source.Indent();
            source.AppendLine($"return {index.EncodingIdentifier};");
            source.Outdent();
        }

        source.AppendLine("default:");
        source.Indent();
        source.AppendLine("throw new ArgumentOutOfRangeException(nameof(encoding), encoding, \"The encoding has more than one byte per character.\");");
        source.Outdent();
        source.CloseBlock();
        source.CloseBlock();
    }
}
