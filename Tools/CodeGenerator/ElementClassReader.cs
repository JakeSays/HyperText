using System;
using System.Collections.Generic;
using System.IO;

namespace HyperText.CodeGenerator;

// Reads the list of element classes. A line looks like "HTMLImageElement | ImageElement | img | |
// An image."
internal static class ElementClassReader
{
    private const string ClassFile = "ElementClasses.txt";
    private const string HtmlFile = "HtmlElements.txt";
    private const string SvgFile = "SvgElements.txt";
    private const string MathMlFile = "MathMlElements.txt";
    private const int FieldCount = 5;
    private const string BaseOption = "base=";

    public static List<ElementClass> Read(string directory)
    {
        var path = Path.Combine(directory, ClassFile);
        var classes = new List<ElementClass>();
        var openTags = new HashSet<string>();
        AddTags(openTags, Path.Combine(directory, HtmlFile), "");
        AddTags(openTags, Path.Combine(directory, SvgFile), ElementClass.SvgPrefix);
        AddTags(openTags, Path.Combine(directory, MathMlFile), ElementClass.MathMlPrefix);
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            var fields = line.SplitFields(FieldCount);
            List<string> classTags = [.. fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries)];
            foreach (var tag in classTags)
            {
                if (!openTags.Remove(tag))
                {
                    throw line.CreateException($"The tag '{tag}' is not known or belongs to another class");
                }
            }

            var options = ReadOptions(line, fields[3], out var baseClass);
            if (fields[4] is "" && !options.HasFlag(ElementClassOptions.Members))
            {
                throw line.CreateException("The class needs a summary");
            }

            classes.Add(new ElementClass(fields[0], fields[1], classTags, options, baseClass, fields[4]));
        }

        return openTags.Count == 0
            ? classes
            : throw DefinitionLine.CreateFileException(path, $"These tags do not belong to a class: {string.Join(' ', openTags)}");
    }

    private static void AddTags(HashSet<string> tags, string path, string prefix)
    {
        foreach (var tag in NameDefinitionReader.Read(path))
        {
            tags.Add(prefix + tag.Name);
        }
    }

    private static ElementClassOptions ReadOptions(DefinitionLine line, string text, out string? baseClass)
    {
        var options = ElementClassOptions.None;
        baseClass = null;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (word.StartsWith(BaseOption, StringComparison.Ordinal))
            {
                baseClass = word[BaseOption.Length..];
                continue;
            }

            options |= word switch
            {
                "members" => ElementClassOptions.Members,
                "constructor" => ElementClassOptions.Constructor,
                "abstract" => ElementClassOptions.Abstract,
                "open" => ElementClassOptions.Open,
                _ => throw line.CreateException($"The option '{word}' is not known"),
            };
        }

        return options;
    }
}
