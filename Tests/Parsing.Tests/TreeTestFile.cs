using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HyperText.Parsing.Tests;

// Reads the tree construction format of html5lib: sections that start with a line such as "#data", and an empty line
// between two cases.
internal static class TreeTestFile
{
    private const string DescriptionSection = "description";
    private const string DataSection = "data";
    private const string ContextSection = "document-fragment";
    private const string ScriptingSection = "script-on";
    private const string TreeSection = "document";

    public static List<TreeTestCase> Read(string path)
    {
        var cases = new List<TreeTestCase>();
        var sections = new Dictionary<string, StringBuilder>(StringComparer.Ordinal);
        var currentSection = "";
        foreach (var line in ReadLines(path))
        {
            if (FindHeading(line) is not { } heading)
            {
                sections[currentSection].Append(line).Append('\n');
                continue;
            }

            if (IsNewCase(heading, currentSection))
            {
                AddCase(sections, cases);
                sections.Clear();
            }

            sections.Add(heading, new StringBuilder());
            currentSection = heading;
        }

        AddCase(sections, cases);
        return cases;
    }

    private static string[] ReadLines(string path)
    {
        var text = File.ReadAllText(path);
        return text.TrimEnd('\n').Split('\n');
    }

    private static string? FindHeading(string line)
    {
        return line.StartsWith('#') && line.Trim() is not "#"
            ? line[1..].Trim()
            : null;
    }

    // A description is optional and comes before the data.
    private static bool IsNewCase(string heading, string currentSection)
    {
        return currentSection is not "" && (heading is DescriptionSection || (heading is DataSection && currentSection is not DescriptionSection));
    }

    private static void AddCase(Dictionary<string, StringBuilder> sections, List<TreeTestCase> cases)
    {
        // The empty line after a case belongs to its last section, which is always the tree.
        var tree = sections[TreeSection].ToString().TrimEnd('\n');
        var input = GetText(sections[DataSection]);
        var context = sections.TryGetValue(ContextSection, out var section)
            ? GetText(section)
            : null;
        var testCase = new TreeTestCase(input, context, sections.ContainsKey(ScriptingSection), tree);
        cases.Add(testCase);
    }

    // The last line break ends the section and is not part of the text.
    private static string GetText(StringBuilder section)
    {
        return section.Length > 0
            ? section.ToString(0, section.Length - 1)
            : "";
    }
}
