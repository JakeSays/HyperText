using System.Collections.Generic;
using System.Linq;

namespace HyperText.CodeGenerator;

// Generates the class that finds a color by its name.
internal sealed class NamedColorGenerator
{
    private const string ClassName = "NamedColors";
    private const string ColorType = "RgbColor";

    private readonly string _definitionFile;
    private readonly List<NamedColor> _colors;

    public NamedColorGenerator(string definitionFile, List<NamedColor> colors)
    {
        _definitionFile = definitionFile;
        _colors = colors;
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
        source.AppendLine($"internal static class {ClassName}");
        source.OpenBlock();
        var maximumLength = _colors.Max(color => color.Name.Length);
        source.AppendLine($"public const int MaximumNameLength = {maximumLength};");
        source.AppendEmptyLine();
        var entries = _colors.Select(CreateEntry).ToList();
        var recognizer = new RecognizerGenerator(source, ColorType);
        recognizer.AppendFind(entries);
        source.CloseBlock();
        return new GeneratedFile($"Parsing/Generated/{ClassName}.cs", source.ToString());
    }

    private static RecognizerEntry CreateEntry(NamedColor color)
    {
        var digits = color.Digits;
        return new RecognizerEntry(color.Name, $"new {ColorType}(0x{digits[..2]}, 0x{digits[2..4]}, 0x{digits[4..]})");
    }
}
