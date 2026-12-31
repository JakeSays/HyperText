using HyperText.Dom;

namespace HyperText.Parsing;

/// <summary>The result of <see cref="XmlParser.ParseDocument" />.</summary>
public sealed class XmlDocumentParseResult
{
    /// <summary>The tree. After an error, this is everything in front of it.</summary>
    public Document Document { get; }

    /// <summary>Whether the tree contains all of the markup.</summary>
    public XmlParseOutcome Outcome { get; }

    /// <summary>
    /// The first error, or null. If the outcome is <see cref="XmlParseOutcome.Complete" />, the
    /// error is one that does not stop the parser, such as an unknown prefix.
    /// </summary>
    public XmlParseError? Error { get; }

    internal XmlDocumentParseResult(Document document, XmlParseOutcome outcome, XmlParseError? error)
    {
        Document = document;
        Outcome = outcome;
        Error = error;
    }
}
