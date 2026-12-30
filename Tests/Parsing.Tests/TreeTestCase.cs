using System.Threading;
using HyperText.Dom;

namespace HyperText.Parsing.Tests;

// One case of the html5lib tree construction tests.
internal sealed class TreeTestCase
{
    private const int MaximumNodeCount = 500_000;
    private const int MaximumOpenElementCount = 5_000;

    public string Input { get; }

    // The context element of a fragment, such as "td" or "svg path". It is null for a document.
    public string? Context { get; }

    public bool RequiresScripting { get; }

    // The tree that the test file specifies, as TreeLog describes it.
    public string Expected { get; }

    // Identifies the case in all files together.
    public string Key => Context is null
        ? TokenLog.Escape(Input)
        : $"{TokenLog.Escape(Input)} in {Context}";

    public TreeTestCase(string input, string? context, bool requiresScripting, string expected)
    {
        Input = input;
        Context = context;
        RequiresScripting = requiresScripting;
        Expected = expected;
    }

    public string Run()
    {
        var options = new HtmlParserOptions(MaximumNodeCount, MaximumOpenElementCount, isScriptingEnabled: RequiresScripting);
        var parser = new HtmlParser(options);
        if (Context is null)
        {
            var documentResult = parser.ParseDocument(Input, CancellationToken.None);
            return TreeLog.Describe(documentResult.Document);
        }

        var contextElement = CreateContextElement(Context);
        var fragmentResult = parser.ParseFragment(Input, contextElement, CancellationToken.None);
        return TreeLog.Describe(fragmentResult.Fragment);
    }

    private static Element CreateContextElement(string context)
    {
        var parts = context.Split(' ');
        var markupNamespace = parts[0] switch
        {
            "svg" => MarkupNamespace.Svg,
            "math" => MarkupNamespace.MathMl,
            _ => MarkupNamespace.Html,
        };
        var document = new Document();
        var name = document.GetElementName(markupNamespace, parts[^1]);
        return document.CreateElement(name);
    }
}
