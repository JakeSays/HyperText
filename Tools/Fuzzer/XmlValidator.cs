using System;
using System.Threading;
using HyperText.Dom;
using HyperText.Parsing;

namespace HyperText.Fuzzer;

// Parses XML as a document and as a fragment, and checks the trees. Most input is not valid, but
// always has a result.
internal sealed class XmlValidator
{
    // The document itself, and the elements of the box that describes an error.
    private const int AdditionalNodeCount = 20;

    private const string ContentType = "application/xml";

    private readonly XmlParserOptions _options;
    private readonly CancellationToken _cancellationToken;

    public XmlValidator(XmlParserOptions options, CancellationToken cancellationToken)
    {
        _options = options;
        _cancellationToken = cancellationToken;
    }

    // Returns the first problem, or null.
    public string? FindProblem(string markup)
    {
        var parser = new XmlParser(_options);
        var result = parser.ParseDocument(markup, ContentType, _cancellationToken);
        var problem = FindTreeProblem(result.Document, result.Outcome, markup);
        if (problem is not null)
        {
            return $"As an XML document: {problem}";
        }

        if (result.Outcome is XmlParseOutcome.Complete && result.Error is null && FindSerializerProblem(parser, result.Document) is { } serializerProblem)
        {
            return $"As an XML document: {serializerProblem}";
        }

        var context = result.Document.DocumentElement ?? result.Document.CreateElement("root");
        var fragmentResult = parser.ParseFragment(markup, context, _cancellationToken);
        problem = FindTreeProblem(fragmentResult.Fragment, fragmentResult.Outcome, markup);
        return problem is null
            ? null
            : $"As an XML fragment: {problem}";
    }

    private string? FindTreeProblem(ContainerNode root, XmlParseOutcome outcome, string markup)
    {
        if (outcome is XmlParseOutcome.Canceled)
        {
            return "Parsing was not finished at the time limit.";
        }

        // If there are only fixed entities, a node consists of at least one character. The last tag
        // can come after text, which is one node more.
        var maximumNodeCount = Math.Min(_options.MaximumNodeCount + 1, markup.Length + _options.MaximumExpandedLength) + AdditionalNodeCount;
        var validator = new TreeValidator(null);
        if (validator.FindProblem(root) is { } problem)
        {
            return problem;
        }

        return validator.NodeCount > maximumNodeCount
            ? $"The tree has {validator.NodeCount} nodes instead of at most {maximumNodeCount}."
            : null;
    }

    // The markup of a valid document stands for the same document.
    private string? FindSerializerProblem(XmlParser parser, Document document)
    {
        var markup = XmlSerializer.Serialize(document, true);

        // The standard does not escape these in text, so the parser turns them into line feeds.
        if (markup.Contains('\r'))
        {
            return null;
        }

        var result = parser.ParseDocument(markup, document.ContentType, _cancellationToken);
        if (result.Outcome is not XmlParseOutcome.Complete || result.Error is not null)
        {
            return $"The markup of the serializer is not valid. {result.Error}";
        }

        return XmlSerializer.Serialize(result.Document) == markup
            ? null
            : "The markup of the serializer stands for something else.";
    }
}
