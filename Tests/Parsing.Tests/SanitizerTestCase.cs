using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using HyperText.Dom;

namespace HyperText.Parsing.Tests;

// One case of the Web Platform Tests for the sanitizer. A case consists of sections that start with
// a line such as "#data", and an empty line ends it.
internal sealed partial class SanitizerTestCase
{
    // The result for a configuration that contradicts itself.
    public const string InvalidConfiguration = "invalid configuration";

    // TreeLog leaves out the identifiers of a doctype if both are empty.
    private const string EmptyIdentifiers = " \"\" \"\"";

    private const int MaximumNodeCount = 500_000;
    private const int MaximumOpenElementCount = 5_000;

    private readonly Dictionary<string, string> _sections;

    public string Input => _sections["data"];

    public string? Configuration => _sections.GetValueOrDefault("config");

    // The browser method that a case is limited to, or null.
    public string? Method => _sections.GetValueOrDefault("method");

    public string Expected => _sections.ContainsKey("error")
        ? InvalidConfiguration
        : Normalize(_sections["document"]);

    private string Context => _sections.GetValueOrDefault("document-fragment", "div");

    private SanitizerTestCase(Dictionary<string, string> sections)
    {
        _sections = sections;
    }

    public static List<SanitizerTestCase> ReadAll(string path)
    {
        return File.ReadAllText(path)
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(text => text.Trim('\n'))
            .Where(text => text is not "")
            .Select(text => new SanitizerTestCase(ReadSections(text)))
            .ToList();
    }

    // Identifies the case in all files together.
    public string GetKey(string method)
    {
        return $"{TokenLog.Escape(Input)} with {Configuration ?? "no configuration"} for {method}";
    }

    // The method is one of the four that browsers have, such as "setHTML". The names with "Unsafe"
    // keep scripts.
    public string Run(string method, string? configuration)
    {
        var isSafe = method is "setHTML" or "parseHTML";
        var isDocument = method is "parseHTML" or "parseHTMLUnsafe";
        if (isSafe && !isDocument && Context is "script")
        {
            // Browsers do not change a script. Our parser does not change the element, so this is
            // up to its caller.
            return "";
        }

        var sanitizer = CreateSanitizer(configuration, isSafe);
        if (configuration is not null && sanitizer is null)
        {
            return InvalidConfiguration;
        }

        if (isSafe)
        {
            sanitizer!.RemoveUnsafe();
        }

        // Browsers parse a fragment as if scripts could run, and a separate document as if they
        // could not.
        var options = new HtmlParserOptions(MaximumNodeCount, MaximumOpenElementCount, isScriptingEnabled: !isDocument, sanitizer: sanitizer);
        var parser = new HtmlParser(options);
        if (isDocument)
        {
            var document = parser.ParseDocument(Input, CancellationToken.None).Document;
            return Check(document);
        }

        var contextDocument = new Document();
        var contextName = contextDocument.GetElementName(MarkupNamespace.Html, Context);
        var fragment = parser.ParseFragment(Input, contextDocument.CreateElement(contextName), CancellationToken.None).Fragment;
        return Check(fragment);
    }

    private static string Check(ContainerNode root)
    {
        TreeCheck.Run(root);
        return TreeLog.Describe(root);
    }

    // The result is null for an invalid configuration, and also if an unsafe method lacks a
    // configuration.
    private static HtmlSanitizer? CreateSanitizer(string? configuration, bool isSafe)
    {
        switch (configuration)
        {
            case null:
                return isSafe
                    ? new HtmlSanitizer()
                    : null;
            case "\"default\"":
                return new HtmlSanitizer();
            default:
                return HtmlSanitizer.Create(SanitizerConfigurationReader.Read(configuration), !isSafe);
        }
    }

    private static Dictionary<string, string> ReadSections(string text)
    {
        var sections = new Dictionary<string, string>(StringComparer.Ordinal);
        var name = "";
        foreach (var line in text.Split('\n'))
        {
            if (line.StartsWith('#'))
            {
                // Two cases repeat a heading.
                name = line[1..];
                sections[name] = "";
                continue;
            }

            sections[name] = sections[name] is ""
                ? line
                : $"{sections[name]}\n{line}";
        }

        return sections;
    }

    // Changes the tree to the exact format of TreeLog. In the files, attributes can have any order,
    // some lines lack a space, and comments contain only the spaces that are in the markup.
    private static string Normalize(string tree)
    {
        var lines = new List<string>();
        var attributes = new List<string>();
        foreach (var line in tree.Replace(EmptyIdentifiers, "", StringComparison.Ordinal).Split('\n'))
        {
            var alignedLine = OddIndentPattern.Replace(line, "$1 ");
            if (AttributePattern.IsMatch(alignedLine))
            {
                attributes.Add(alignedLine);
                continue;
            }

            lines.AddRange(attributes.Order(StringComparer.Ordinal));
            attributes.Clear();
            lines.Add(CommentPattern.Replace(alignedLine, "$1<!-- $2 -->"));
        }

        lines.AddRange(attributes.Order(StringComparer.Ordinal));
        return string.Join('\n', lines);
    }

    [GeneratedRegex("^(\\| (?:  )* )(?=[^ ])")]
    private static partial Regex OddIndentPattern { get; }

    [GeneratedRegex("^\\| +[^ <\"][^\"]*=\"")]
    private static partial Regex AttributePattern { get; }

    [GeneratedRegex("^(\\| +)<!--(.*)-->$")]
    private static partial Regex CommentPattern { get; }
}
