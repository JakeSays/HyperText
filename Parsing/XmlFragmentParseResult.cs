using HyperText.Dom;

namespace HyperText.Parsing;

/// <summary>The result of <see cref="XmlParser.ParseFragment" />.</summary>
public sealed class XmlFragmentParseResult
{
    /// <summary>
    /// The nodes, which belong to the document of the context element but are not in its tree yet. After an error, this is
    /// everything in front of it.
    /// </summary>
    public DocumentFragment Fragment { get; }

    /// <summary>Whether the fragment contains all of the markup.</summary>
    public XmlParseOutcome Outcome { get; }

    /// <summary>
    /// The first error, or null. If the outcome is <see cref="XmlParseOutcome.Complete" />, the error is one that does not stop
    /// the parser, such as an unknown prefix.
    /// </summary>
    public XmlParseError? Error { get; }

    internal XmlFragmentParseResult(DocumentFragment fragment, XmlParseOutcome outcome, XmlParseError? error)
    {
        Fragment = fragment;
        Outcome = outcome;
        Error = error;
    }
}
