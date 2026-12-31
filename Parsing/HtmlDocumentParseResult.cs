using HyperText.Dom;

namespace HyperText.Parsing;

/// <summary>The result of <see cref="HtmlParser.ParseDocument" />.</summary>
public sealed class HtmlDocumentParseResult
{
    /// <summary>
    /// The tree, which always has <c>html</c>, <c>head</c>, and <c>body</c> or <c>frameset</c>.
    /// </summary>
    public Document Document { get; }

    /// <summary>Whether the tree contains all of the markup.</summary>
    public HtmlParseOutcome Outcome { get; }

    internal HtmlDocumentParseResult(Document document, HtmlParseOutcome outcome)
    {
        Document = document;
        Outcome = outcome;
    }
}
