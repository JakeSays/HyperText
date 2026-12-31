using System;
using System.Text;
using System.Threading;
using HyperText.Dom;
using HyperText.Parsing;

namespace HyperText.Fuzzer;

// Decodes and parses a message, as a document and as a fragment, in HTML and in XML, and checks the
// results.
internal sealed class MessageCase : FuzzCase
{
    // The document itself and the elements that every one has.
    private const int RequiredNodeCount = 10;

    private const int MaximumExpandedLength = 100_000;

    public string? Charset { get; }

    // For the second run, in which the message is parsed as a fragment.
    public Element ContextElement { get; }

    public HtmlParserOptions ParserOptions { get; }

    // The rules of the sanitizer in the options, or null if there is none.
    public HtmlSanitizerConfiguration? SanitizerRules { get; }

    public override string FileExtension => "html";

    public MessageCase(int number, byte[] bytes, string? charset, Element contextElement, HtmlParserOptions parserOptions, HtmlSanitizerConfiguration? sanitizerRules)
        : base(number, bytes)
    {
        Charset = charset;
        ContextElement = contextElement;
        ParserOptions = parserOptions;
        SanitizerRules = sanitizerRules;
    }

    public override string Describe()
    {
        var charset = Charset is null
            ? "none"
            : $"'{Charset}'";
        return $"""
            charset: {charset}
            context: {ContextElement.Name.Namespace} {ContextElement.Name}
            node limit: {ParserOptions.MaximumNodeCount}
            open element limit: {ParserOptions.MaximumOpenElementCount}
            depth limit: {ParserOptions.MaximumTreeDepth}
            sanitizer: {SanitizerRules is not null}
            """;
    }

    public override CaseResult Check(CancellationToken cancellationToken)
    {
        var text = HtmlDecoder.Decode(Bytes, Charset).Text;
        var parser = new HtmlParser(ParserOptions);

        var documentResult = parser.ParseDocument(text, cancellationToken);
        var sanitizerValidator = SanitizerRules is null
            ? null
            : new SanitizerValidator(SanitizerRules);
        var documentValidator = new TreeValidator(sanitizerValidator);
        var problem = FindTextProblem(text)
            ?? documentValidator.FindProblem(documentResult.Document)
            ?? FindDocumentProblem(documentResult.Document, sanitizerValidator is not null)
            ?? FindLimitProblem(documentResult.Outcome, documentValidator);
        if (problem is not null)
        {
            return new CaseResult($"As a document: {problem}", documentValidator.MaximumDepth);
        }

        var fragmentResult = parser.ParseFragment(text, ContextElement, cancellationToken);
        var fragmentValidator = new TreeValidator(sanitizerValidator);
        problem = fragmentValidator.FindProblem(fragmentResult.Fragment)
            ?? FindLimitProblem(fragmentResult.Outcome, fragmentValidator);
        var maximumDepth = Math.Max(documentValidator.MaximumDepth, fragmentValidator.MaximumDepth);
        return problem is null
            ? new CaseResult(FindXmlProblem(cancellationToken), maximumDepth)
            : new CaseResult($"As a fragment: {problem}", maximumDepth);
    }

    private static string? FindTextProblem(string text)
    {
        var rest = text.AsSpan();
        while (!rest.IsEmpty)
        {
            var index = rest.IndexOfAnyInRange('\uD800', '\uDFFF');
            if (index < 0)
            {
                return null;
            }

            rest = rest[index..];
            if (!Rune.TryGetRuneAt(text, text.Length - rest.Length, out var character))
            {
                return "The decoder produced half of a surrogate pair.";
            }

            rest = rest[character.Utf16SequenceLength..];
        }

        return null;
    }

    // A sanitizer can remove the elements that every other document has.
    private static string? FindDocumentProblem(Document document, bool isSanitized)
    {
        var isComplete = document.DocumentElement?.Tag is HtmlTag.Html && document.Head is not null && document.Body is not null;
        return isComplete || isSanitized
            ? null
            : "The html, head or body element is missing.";
    }

    private string? FindLimitProblem(HtmlParseOutcome outcome, TreeValidator validator)
    {
        if (outcome is HtmlParseOutcome.Canceled)
        {
            return "Parsing was not finished at the time limit.";
        }

        // The last tag before the limit can add as many elements as can be open.
        var maximumNodeCount = ParserOptions.MaximumNodeCount + ParserOptions.MaximumOpenElementCount + RequiredNodeCount;
        return validator.NodeCount > maximumNodeCount
            ? $"The tree has {validator.NodeCount} nodes instead of at most {maximumNodeCount}."
            : null;
    }

    private string? FindXmlProblem(CancellationToken cancellationToken)
    {
        var text = XmlDecoder.Decode(Bytes, Charset).Text;
        var options = new XmlParserOptions(ParserOptions.MaximumNodeCount, MaximumExpandedLength, true);
        var validator = new XmlValidator(options, cancellationToken);
        return FindTextProblem(text) ?? validator.FindProblem(text);
    }
}
