using System;
using System.Text;
using System.Threading;
using Std.Html.Dom;
using Std.Html.Parsing;

namespace Std.Html.Fuzzer;

// Decodes and parses the message of a case, as a document and as a fragment, in HTML and in XML, and checks the results.
internal sealed class CaseRunner
{
    // The document itself and the elements that every one has.
    private const int RequiredNodeCount = 10;

    private const int MaximumExpandedLength = 100_000;

    private readonly TimeSpan _timeLimit;

    public CaseRunner(TimeSpan timeLimit)
    {
        _timeLimit = timeLimit;
    }

    public CaseResult Run(FuzzCase fuzzCase)
    {
        try
        {
            return CheckCase(fuzzCase);
        }
        catch (Exception exception)
        {
            // Any exception at all is a defect of the parser.
            return new CaseResult(exception.ToString(), 0);
        }
    }

    private CaseResult CheckCase(FuzzCase fuzzCase)
    {
        using var cancellation = new CancellationTokenSource(_timeLimit);
        var text = HtmlDecoder.Decode(fuzzCase.Bytes, fuzzCase.Charset).Text;
        var parser = new HtmlParser(fuzzCase.ParserOptions);

        var documentResult = parser.ParseDocument(text, cancellation.Token);
        var sanitizerValidator = fuzzCase.SanitizerRules is null
            ? null
            : new SanitizerValidator(fuzzCase.SanitizerRules);
        var documentValidator = new TreeValidator(sanitizerValidator);
        var problem = FindTextProblem(text)
            ?? documentValidator.FindProblem(documentResult.Document)
            ?? FindDocumentProblem(documentResult.Document, sanitizerValidator is not null)
            ?? FindLimitProblem(documentResult.Outcome, documentValidator, fuzzCase.ParserOptions);
        if (problem is not null)
        {
            return new CaseResult($"As a document: {problem}", documentValidator.MaximumDepth);
        }

        var fragmentResult = parser.ParseFragment(text, fuzzCase.ContextElement, cancellation.Token);
        var fragmentValidator = new TreeValidator(sanitizerValidator);
        problem = fragmentValidator.FindProblem(fragmentResult.Fragment)
            ?? FindLimitProblem(fragmentResult.Outcome, fragmentValidator, fuzzCase.ParserOptions);
        var maximumDepth = Math.Max(documentValidator.MaximumDepth, fragmentValidator.MaximumDepth);
        return problem is null
            ? new CaseResult(FindXmlProblem(fuzzCase, cancellation.Token), maximumDepth)
            : new CaseResult($"As a fragment: {problem}", maximumDepth);
    }

    private static string? FindXmlProblem(FuzzCase fuzzCase, CancellationToken cancellationToken)
    {
        var text = XmlDecoder.Decode(fuzzCase.Bytes, fuzzCase.Charset).Text;
        var options = new XmlParserOptions(fuzzCase.ParserOptions.MaximumNodeCount, MaximumExpandedLength, true);
        var validator = new XmlValidator(options, cancellationToken);
        return FindTextProblem(text) ?? validator.FindProblem(text);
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

    private static string? FindLimitProblem(HtmlParseOutcome outcome, TreeValidator validator, HtmlParserOptions options)
    {
        if (outcome is HtmlParseOutcome.Canceled)
        {
            return "Parsing was not finished at the time limit.";
        }

        // The last tag before the limit can add as many elements as can be open.
        var maximumNodeCount = options.MaximumNodeCount + options.MaximumOpenElementCount + RequiredNodeCount;
        return validator.NodeCount > maximumNodeCount
            ? $"The tree has {validator.NodeCount} nodes instead of at most {maximumNodeCount}."
            : null;
    }
}
