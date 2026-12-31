using HyperText.Dom;

namespace HyperText.Parsing;

/// <summary>The result of <see cref="HtmlParser.ParseFragment" />.</summary>
public sealed class HtmlFragmentParseResult
{
    /// <summary>
    /// The nodes, which belong to the document of the context element but are not in its tree yet.
    /// </summary>
    public DocumentFragment Fragment { get; }

    /// <summary>Whether the fragment contains all of the markup.</summary>
    public HtmlParseOutcome Outcome { get; }

    internal HtmlFragmentParseResult(DocumentFragment fragment, HtmlParseOutcome outcome)
    {
        Fragment = fragment;
        Outcome = outcome;
    }
}
