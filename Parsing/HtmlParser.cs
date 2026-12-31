using System;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

/// <summary>Turns markup into the tree that Chromium creates for it.</summary>
/// <remarks>
/// <para>
/// Invalid markup is not an error. The parser repairs it by the rules that all browsers share.
/// Markup that would need too much memory or time stops the parser early, at the limits of
/// <see cref="HtmlParserOptions" />.
/// </para>
/// <para>
/// An instance can be used by several threads at the same time, except for fragments of the same
/// document.
/// </para>
/// </remarks>
public sealed class HtmlParser
{
    private const int TokensPerCancellationCheck = 256;

    private readonly HtmlParserOptions _options;

    /// <summary>Creates a parser.</summary>
    /// <param name="options">The limits.</param>
    public HtmlParser(HtmlParserOptions options)
    {
        _options = options;
    }

    /// <summary>Parses a whole document. Missing parts, such as <c>body</c>, are added.</summary>
    /// <param name="markup">The markup.</param>
    /// <param name="cancellationToken">
    /// Stops the operation early. The result then has the nodes that were created so far.
    /// </param>
    /// <returns>The document and the outcome.</returns>
    public HtmlDocumentParseResult ParseDocument(string markup, CancellationToken cancellationToken)
    {
        var document = new Document();
        var tokenizer = new HtmlTokenizer(markup);
        var builder = new HtmlTreeBuilder(tokenizer, _options, document);
        var outcome = BuildTree(tokenizer, builder, cancellationToken);
        return new HtmlDocumentParseResult(document, outcome);
    }

    /// <summary>Parses markup that will be the content of an element.</summary>
    /// <param name="markup">The markup.</param>
    /// <param name="contextElement">
    /// The element, which decides how the markup is read. For example, a table row is only possible
    /// in a table. The element itself does not change.
    /// </param>
    /// <param name="cancellationToken">
    /// Stops the operation early. The result then has the nodes that were created so far.
    /// </param>
    /// <returns>The nodes and the outcome.</returns>
    public HtmlFragmentParseResult ParseFragment(string markup, Element contextElement, CancellationToken cancellationToken)
    {
        return ParseContent(markup, contextElement, contextElement, cancellationToken);
    }

    // The container receives the nodes, and determines the definitions of custom elements. For a
    // shadow root, this is not the context, which determines the rules for the markup.
    internal HtmlFragmentParseResult ParseContent(string markup, Element contextElement, ContainerNode? container, CancellationToken cancellationToken)
    {
        using var operation = ChangeOperation.Begin();
        var fragment = contextElement.Document.CreateFragment();
        fragment.BelongsToTemplate = container is TemplateElement or { BelongsToTemplate: true };
        var tokenizer = new HtmlTokenizer(markup);
        var builder = new HtmlTreeBuilder(tokenizer, _options, fragment, contextElement, container?.ChildRegistry ?? default);
        var outcome = BuildTree(tokenizer, builder, cancellationToken);
        fragment.Document.UpgradeSubtree(fragment);
        return new HtmlFragmentParseResult(fragment, outcome);
    }

    /// <summary>Creates the document that a browser displays for a plain text file.</summary>
    /// <param name="text">The text, in which nothing is markup.</param>
    /// <param name="cancellationToken">
    /// Stops the operation early. The result then has the nodes that were created so far.
    /// </param>
    /// <returns>The document and the outcome.</returns>
    public HtmlDocumentParseResult ParseText(string text, CancellationToken cancellationToken)
    {
        var document = new Document();
        var tokenizer = new HtmlTokenizer(text);

        // A sanitizer is for markup. Here it could only remove the elements that display the text.
        var options = new HtmlParserOptions(_options.MaximumNodeCount, _options.MaximumOpenElementCount, _options.MaximumTreeDepth);
        var builder = new HtmlTreeBuilder(tokenizer, options, document);
        if (text is not "")
        {
            builder.BeginTextDocument();
        }

        var outcome = BuildTree(tokenizer, builder, cancellationToken);
        document.Mode = DocumentMode.NoQuirks;
        return new HtmlDocumentParseResult(document, outcome);
    }

    /// <summary>
    /// Creates the document that a browser displays for the source of a page: numbered lines, with
    /// a class for each kind of markup.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <param name="isMarkup">
    /// Whether the source is HTML or XML. Any other text has only line numbers.
    /// </param>
    /// <param name="wrapsLines">Whether long lines are wrapped at first.</param>
    /// <param name="cancellationToken">
    /// Stops the operation early. The result then has the nodes that were created so far.
    /// </param>
    /// <returns>The document and the outcome.</returns>
    public HtmlDocumentParseResult ParseSourceView(string source, bool isMarkup, bool wrapsLines, CancellationToken cancellationToken)
    {
        var document = new Document();
        var tokenizer = new HtmlTokenizer(source);
        if (!isMarkup)
        {
            tokenizer.State = HtmlTokenizerState.PlainText;
        }

        var builder = new SourceViewBuilder(document, wrapsLines);
        var outcome = BuildSourceView(source, tokenizer, builder, cancellationToken);
        return new HtmlDocumentParseResult(document, outcome);
    }

    private HtmlParseOutcome BuildSourceView(string source, HtmlTokenizer tokenizer, SourceViewBuilder builder, CancellationToken cancellationToken)
    {
        var tagNames = new Document();
        var tokenCount = 0L;
        var start = 0;
        while (true)
        {
            if (tokenCount % TokensPerCancellationCheck == 0 && cancellationToken.IsCancellationRequested)
            {
                return HtmlParseOutcome.Canceled;
            }

            var token = tokenizer.ReadToken();
            var end = token.Kind is HtmlTokenKind.EndOfFile
                ? source.Length
                : tokenizer.TokenEnd;
            builder.Add(token, source.AsSpan(start..end));
            if (token.Kind is HtmlTokenKind.EndOfFile)
            {
                return HtmlParseOutcome.Complete;
            }

            if (builder.NodeCount >= _options.MaximumNodeCount)
            {
                return HtmlParseOutcome.NodeLimitReached;
            }

            if (token.Kind is HtmlTokenKind.StartTag)
            {
                var name = tagNames.GetElementName(MarkupNamespace.Html, token.Name);
                tokenizer.SetStateAfterStartTag(name.Tag, _options.IsScriptingEnabled);
            }

            start = end;
            tokenCount++;
        }
    }

    private HtmlParseOutcome BuildTree(HtmlTokenizer tokenizer, HtmlTreeBuilder builder, CancellationToken cancellationToken)
    {
        var tokenCount = 0L;
        while (true)
        {
            if (tokenCount % TokensPerCancellationCheck == 0 && cancellationToken.IsCancellationRequested)
            {
                builder.Finish();
                return HtmlParseOutcome.Canceled;
            }

            var token = tokenizer.ReadToken();
            builder.ProcessToken(token);
            if (token.Kind is HtmlTokenKind.EndOfFile)
            {
                return builder.CopySelectedOptions(_options.MaximumNodeCount)
                    ? HtmlParseOutcome.Complete
                    : HtmlParseOutcome.NodeLimitReached;
            }

            if (builder.NodeCount >= _options.MaximumNodeCount)
            {
                builder.Finish();
                return HtmlParseOutcome.NodeLimitReached;
            }

            if (builder.OpenElementCount >= _options.MaximumOpenElementCount)
            {
                builder.Finish();
                return HtmlParseOutcome.OpenElementLimitReached;
            }

            tokenCount++;
        }
    }
}
