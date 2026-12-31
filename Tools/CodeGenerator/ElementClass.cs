using System;
using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// The C# class for one interface of an element, or for a mixin that several interfaces have in
// common.
internal sealed class ElementClass
{
    // What comes in front of the tags of the other two languages.
    public const string SvgPrefix = "svg:";
    public const string MathMlPrefix = "math:";

    private const string OutputDirectory = "Dom/Generated";
    private const string RootNamespace = "HyperText.Dom";

    // The classes of these languages start with the same letters as their directories.
    private static readonly string[] LanguageDirectories = ["Svg", "MathMl"];

    public string InterfaceName { get; }

    public string ClassName { get; }

    // The tags that lead to this class.
    public List<string> Tags { get; }

    public ElementClassOptions Options { get; }

    // Null means the class of the base interface.
    public string? BaseClass { get; }

    public string Summary { get; }

    // The other part of the class is in the same directory of the project, so both parts have the
    // same namespace.
    public string Namespace => Directory.Length is 0
        ? RootNamespace
        : $"{RootNamespace}.{Directory}";

    public string OutputFile => Directory.Length is 0
        ? $"{OutputDirectory}/{ClassName}.cs"
        : $"{OutputDirectory}/{Directory}/{ClassName}.cs";

    private string Directory => ClassName switch
    {
        "Element" => "",
        "ElementInternals" => "CustomElements",
        _ => Array.Find(LanguageDirectories, language => ClassName.StartsWith(language, StringComparison.Ordinal)) ?? "Elements",
    };

    public ElementClass(string interfaceName, string className, List<string> tags, ElementClassOptions options, string? baseClass, string summary)
    {
        InterfaceName = interfaceName;
        ClassName = className;
        Tags = tags;
        Options = options;
        BaseClass = baseClass;
        Summary = summary;
    }
}
